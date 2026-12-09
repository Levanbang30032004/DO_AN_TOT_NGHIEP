using System.Text.Json;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Internship.ViewModels;

namespace Gv03Checks;
internal static partial class Entry
{
    private static void AllocationPreferenceUnit()
    {
        var checks=new List<string>();void Check(bool ok,string label){if(!ok)throw new InvalidOperationException(label);checks.Add(label);Console.WriteLine("PASS FIXLAB06 UNIT "+label);}
        AllocationPosition Position(int id,int quota=1,int taken=0)=>new(id,id,"Company "+id,"Position "+id,null,"Requirements",null,quota,taken,0,taken,null,true,"v1");
        AllocationChoice Student(int id,string code,decimal gpa,params int[] positions)=>new(id,code,code,"Test",1,"Teacher",id,null,null,null,"Ready",gpa,null,1,"Ready","Ready",positions.Select((p,i)=>new AllocationPreferenceChoice(i+1,p,p,"Company "+p,"Position "+p,null)).ToArray());
        var people=new[]{Student(1,"A",4m,1),Student(2,"B",3.5m,1,2),Student(3,"C",3m,2)};var positions=new[]{Position(1),Position(2)};var result=InternshipAllocationService.AllocatePreferences(people,positions);
        Check(result.Single(r=>r.Code=="A").PositionId==1&&result.Single(r=>r.Code=="C").PositionId==2&&result.Single(r=>r.Code=="B").State=="NoCapacity","approved rank-first example gives A-X and C-Y, not student-first GPA allocation");
        var repeated=InternshipAllocationService.AllocatePreferences(people,positions);Check(result.SequenceEqual(repeated),"repeated identical inputs give identical output without Random");var permuted=InternshipAllocationService.AllocatePreferences(people.Reverse().ToArray(),positions.Reverse().ToArray());Check(result.OrderBy(r=>r.StudentId).SequenceEqual(permuted.OrderBy(r=>r.StudentId)),"input enumeration order does not alter assignments");
        var enough=InternshipAllocationService.AllocatePreferences(people,[Position(1,10),Position(2,10)]);Check(enough.All(r=>r.Priority==1&&r.Error==null),"sufficient capacity gives every student their first preference");
        var full=InternshipAllocationService.AllocatePreferences(people,[Position(1,1,1),Position(2,1,1)]);Check(full.All(r=>r.State=="NoCapacity"),"preexisting pending occupancy prevents overbooking");
        var deep=InternshipAllocationService.AllocatePreferences([Student(10,"D",3m,1,2,3,4,5,6)],Enumerable.Range(1,6).Select(id=>Position(id,1,id<6?1:0)).ToArray());Check(deep.Single().Priority==6,"the algorithm evaluates every priority through NV6");
        var tie=InternshipAllocationService.AllocatePreferences([Student(20,"Z",3m,1),Student(30,"A",3m,1)],[Position(1)]);Check(tie.Single(r=>r.Code=="A").Error==null,"equal GPA uses ordinal student code consistently");
        var idTie=InternshipAllocationService.AllocatePreferences([Student(20,"A",3m,1),Student(10,"A",3m,1)],[Position(1)]);Check(idTie.Single(r=>r.StudentId==10).Error==null,"ID is the final deterministic tie-break");
        var invalid=Student(4,"E",4m,1) with{Wishes=[new(1,1,1,"Company","Position","Inactive company")]};Check(InternshipAllocationService.AllocatePreferences([invalid],[Position(1)]).Single().Error!=null,"an invalid preference cannot receive a seat");
        var blocked=Student(5,"F",4m,1) with{State="MissingGpa",Error="Missing GPA"};Check(InternshipAllocationService.AllocatePreferences([blocked],[Position(1)]).Single().State=="MissingGpa","blocked academic source retains its reason and is never allocated");
        try{InternshipAllocationService.AllocatePreferences([Student(1,"A",4m,1)],[Position(1),Position(2)],new Dictionary<int,int?>{{1,2}});throw new InvalidOperationException("Expected out-of-wish rejection");}catch(InternshipRuleException e){Check(e.Status==422,"manual override outside registered preferences is rejected");}
        Directory.CreateDirectory(AllocationPreferenceFolder);File.WriteAllText(Path.Combine(AllocationPreferenceFolder,"unit.json"),JsonSerializer.Serialize(new{Passed=checks.Count,Failed=0,Checks=checks,DatabaseAccess=false},new JsonSerializerOptions{WriteIndented=true}));
    }
}
