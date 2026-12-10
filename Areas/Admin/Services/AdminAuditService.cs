using DoAnTotNghiep.Areas.Admin.ViewModels;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Shared.Services;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Areas.Admin.Services;

public sealed class AdminAuditService(DoAnDbContext db)
{
    public async Task<AuditEventPage> ListAsync(string? search,string? action,int page,int actor)
    {
        await InternshipSupport.AuthorizeAsync(db,new(actor,AppRoles.Admin),AppRoles.Admin);
        search=ManagementSupport.Clean(search);if(search?.Length>150)search=search[..150];
        action=ManagementSupport.Clean(action);InternshipSupport.Require(action==null||action.Length<=150,"Loại sự kiện không hợp lệ.");
        var query=db.AuditLogs.AsNoTracking();
        if(search!=null)query=query.Where(l=>l.ActionType.Contains(search)||l.EntityName.Contains(search)||(l.EntityId!=null&&l.EntityId.Contains(search))||(l.ActorUser!=null&&l.ActorUser.FullName.Contains(search)));
        if(action!=null)query=query.Where(l=>l.ActionType==action);
        var total=await query.CountAsync();page=Math.Clamp(page,1,Math.Max(1,(total+19)/20));
        var rows=await query.OrderByDescending(l=>l.LogId).Skip((page-1)*20).Take(20).Select(l=>new AuditEventRow(l.LogId,l.CreatedAt,l.ActorUser==null?"Hệ thống":l.ActorUser.FullName,l.ActionType,l.EntityName,l.EntityId)).ToArrayAsync();
        var actions=await db.AuditLogs.AsNoTracking().Select(l=>l.ActionType).Distinct().Order().ToArrayAsync();
        // Payloads may contain historical receipts. Do not print raw JSON,
        // private file keys or receipt data into a general navigation screen.
        return new(search,action,page,total,rows,actions);
    }
}
