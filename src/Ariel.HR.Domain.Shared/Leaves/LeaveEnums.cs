namespace Ariel.HR.Leaves
{
    public enum LeaveStatus { Pending = 1, Approved = 2, Rejected = 3, Cancelled = 4 }
    public enum LeaveType
    {
        CasualLeave = 1, SickLeave = 2, EarnedLeave = 3,
        MaternityLeave = 4, PaternityLeave = 5, CompOffLeave = 6,
        UnpaidLeave = 7, BereavementLeave = 8
    }
}
