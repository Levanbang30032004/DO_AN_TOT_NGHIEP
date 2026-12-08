namespace DoAnTotNghiep.Features.Shared.Services;

// Native checks inject failures at transaction boundaries. Production never
// accepts a failure switch from configuration, a request or a user.
public interface ISupervisionWorkflowFaults { void Hit(string checkpoint); }
public sealed class NoSupervisionWorkflowFaults:ISupervisionWorkflowFaults { public void Hit(string checkpoint){} }
