using DoAnTotNghiep.Features.Notifications.Services;
using System.Net;
using System.Net.Sockets;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.FileProviders;
using Stage1Checks;

namespace Stage4Checks;
internal static partial class Entry
{
    private sealed class FakeSmtp:ISmtpTransport
    {
        public bool Fail {get;set;}
        public List<(SmtpSettings Settings,OutgoingEmail Message)> Messages {get;}=[];
        public Task SendAsync(SmtpSettings settings,OutgoingEmail message,CancellationToken cancellation)
        {if(Fail)throw new System.Net.Mail.SmtpException("Synthetic delivery failure");Messages.Add((settings,message));return Task.CompletedTask;}
    }
    private sealed class EmailEnvironment(string root,string name):IWebHostEnvironment
    {
        public string EnvironmentName{get;set;}=name;
        public string ApplicationName{get;set;}="DoAnTotNghiep";
        public string ContentRootPath{get;set;}=root;
        public string WebRootPath{get;set;}=Path.Combine(root,"wwwroot");
        public IFileProvider ContentRootFileProvider{get;set;}=new NullFileProvider();
        public IFileProvider WebRootFileProvider{get;set;}=new NullFileProvider();
    }
    private static async Task EmailChecks(TestApp app,Checks c)
    {
        var values=new Dictionary<string,string?> {
            ["Email:Provider"]="Smtp",["Email:Smtp:Host"]="smtp.example.invalid",["Email:Smtp:Port"]="587",
            ["Email:Smtp:From"]="noreply@example.invalid",["Email:Smtp:Username"]="fixture",["Email:Smtp:Password"]="synthetic-only",
            ["Account:PublicBaseUrl"]="https://portal.example.invalid"
        };
        var config=new ConfigurationBuilder().AddInMemoryCollection(values).Build();var fake=new FakeSmtp();
        var sender=new ConfiguredEmailSender(new EmailEnvironment(app.TempRoot,"Production"),config,fake);
        c.That(sender.Available,"Configured Production SMTP is available without hardcoded credentials");
        await sender.SendAsync(new("student@example.invalid","Thông báo kiểm thử","<p>Chỉ dữ liệu tổng hợp</p>"));
        c.That(fake.Messages.Count==1 && fake.Messages[0].Settings.StartTls,"Production sender passes STARTTLS configuration to injected transport");
        foreach(var (key,value) in new[]{("Email:Smtp:StartTls","false"),("Email:Smtp:StartTls","nonsense"),("Email:Smtp:Port","465"),("Email:Smtp:Host","bad\r\nhost"),("Email:Smtp:Password",""),("Email:Smtp:From","bad-address")}) {
            var invalid=new Dictionary<string,string?>(values){[key]=value};
            c.That(!new ConfiguredEmailSender(new EmailEnvironment(app.TempRoot,"Production"),new ConfigurationBuilder().AddInMemoryCollection(invalid).Build(),fake).Available,"Invalid/insecure SMTP fails closed: "+key);
        }
        c.That(!new ConfiguredEmailSender(new EmailEnvironment(app.TempRoot,"Production"),new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>{["Email:Provider"]="DevMail"}).Build(),fake).Available,"Production cannot silently write a DevMail reset message");
        using var production=app.WithWebHostBuilder(builder=>{
            builder.UseEnvironment("Production");builder.ConfigureAppConfiguration((_,b)=>b.AddInMemoryCollection(values));
            builder.ConfigureTestServices(services=>{services.RemoveAll<ISmtpTransport>();services.AddSingleton<ISmtpTransport>(fake);});
        });
        using var client=production.CreateClient(new WebApplicationFactoryClientOptions{AllowAutoRedirect=false,BaseAddress=new("https://localhost")});
        var known=await Checks.Post(client,"/Account/ForgotPassword","/Account/ForgotPassword",new(){["Email"]="student@example.invalid"});
        var unknown=await Checks.Post(client,"/Account/ForgotPassword","/Account/ForgotPassword",new(){["Email"]="missing@example.invalid"});
        c.That(Checks.Redirect(known) && known.StatusCode==unknown.StatusCode && known.Headers.Location==unknown.Headers.Location,"Known/unknown recovery requests have the same public status and redirect");
        var mail=fake.Messages.Last().Message;
        var link=WebUtility.HtmlDecode(Regex.Match(mail.Html,"href=\"([^\"]+)\"").Groups[1].Value);
        c.That(mail.Recipient=="student@example.invalid" && link.StartsWith("https://portal.example.invalid/Account/ResetPassword?token=") && !mail.Html.Contains("PasswordHash"),"Vietnamese reset template uses configured HTTPS URL and no private hash");
        var token=Uri.UnescapeDataString(new Uri(link).Query["?token=".Length..]);
        var reset=await Checks.Post(client,"/Account/ResetPassword?token="+Uri.EscapeDataString(token),"/Account/ResetPassword",new(){["Token"]=token,["NewPassword"]="Synthetic_Recovery_2026!",["ConfirmPassword"]="Synthetic_Recovery_2026!"});
        c.That(Checks.Redirect(reset),"Real recovery POST consumes token from fake Production SMTP message");
        var replay=await Checks.Post(client,"/Account/Login","/Account/ResetPassword",new(){["Token"]=token,["NewPassword"]="Synthetic_Replay_2026!",["ConfirmPassword"]="Synthetic_Replay_2026!"});
        c.That(!Checks.Redirect(replay),"Delivered recovery token is single-use");
        fake.Fail=true;
        var failed=await Checks.Post(client,"/Account/ForgotPassword","/Account/ForgotPassword",new(){["Email"]="student@example.invalid"});
        c.That(Checks.Redirect(failed) && failed.Headers.Location==unknown.Headers.Location,"SMTP failure does not reveal account existence or return an exception page");
        var loopback=new TcpListener(IPAddress.Loopback,0);loopback.Start();var port=((IPEndPoint)loopback.LocalEndpoint).Port;
        var received="";
        var receiver=Task.Run(async()=>{
            using var socket=await loopback.AcceptTcpClientAsync();using var stream=socket.GetStream();
            using var reader=new StreamReader(stream);using var writer=new StreamWriter(stream){AutoFlush=true,NewLine="\r\n"};
            await writer.WriteLineAsync("220 localhost synthetic SMTP");
            while(await reader.ReadLineAsync() is string line) {
                if(line.StartsWith("EHLO"))await writer.WriteLineAsync("250 localhost");
                else if(line.StartsWith("MAIL") || line.StartsWith("RCPT") || line=="RSET")await writer.WriteLineAsync("250 OK");
                else if(line=="DATA") {await writer.WriteLineAsync("354 data");while(await reader.ReadLineAsync() is string data && data!=".")received+=data+"\n";await writer.WriteLineAsync("250 accepted");}
                else if(line=="QUIT"){await writer.WriteLineAsync("221 bye");break;}
                else await writer.WriteLineAsync("250 OK");
            }
        });
        try {
            var loopConfig=new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?> {
                ["Email:Provider"]="Smtp",["Email:Smtp:Host"]="127.0.0.1",["Email:Smtp:Port"]=port.ToString(),["Email:Smtp:From"]="fixture@example.invalid",["Email:Smtp:StartTls"]="false"
            }).Build();
            var actual=new ConfiguredEmailSender(new EmailEnvironment(app.TempRoot,"Testing"),loopConfig,new SystemSmtpTransport());
            await actual.SendAsync(new("recipient@example.invalid","SMTP fixture","<p>SYNTHETIC_SMTP_ONLY</p>"));
            await receiver.WaitAsync(TimeSpan.FromSeconds(5));
            var expected=System.Text.Encoding.UTF8.GetBytes("<p>SYNTHETIC_SMTP_ONLY</p>");
            c.That((received.Contains("SYNTHETIC_SMTP_ONLY") || received.Contains(Convert.ToBase64String(expected))) && received.Contains("Content-Type: text/html"),"System SMTP transport delivers only to the local fake server");
        } finally{loopback.Stop();}
        c.That(!loopback.Server.IsBound,"Fake SMTP listener is disposed after testing");
    }
}
