namespace Ariel.HR.Recruitment
{
    public enum ApplicationStatus
    {
        Applied = 1, Shortlisted = 2, InterviewScheduled = 3,
        InterviewDone = 4, Offered = 5, Hired = 6, Rejected = 7, Withdrawn = 8
    }
    public enum JobStatus { Open = 1, OnHold = 2, Closed = 3, Filled = 4 }
    public enum InterviewType { Phone = 1, Video = 2, InPerson = 3, Technical = 4, HR = 5 }
}
