using System;
using Volo.Abp.Domain.Entities.Auditing;

namespace Ariel.HR.Recruitment
{
    public class Interview : AuditedAggregateRoot<Guid>
    {
        public Guid CandidateId { get; set; }
        public InterviewType Type { get; set; }
        public int Round { get; set; }
        public DateTime ScheduledAt { get; set; }
        public int DurationMinutes { get; set; }
        public Guid InterviewerId { get; set; }
        public string MeetingLink { get; set; }
        public string Venue { get; set; }
        public string Status { get; set; } // Scheduled, Completed, Cancelled, NoShow
        public Rating? Rating { get; set; }
        public string Feedback { get; set; }
        public bool IsRecommended { get; set; }

        protected Interview() { }

        public Interview(Guid id, Guid candidateId, InterviewType type,
            int round, DateTime scheduledAt, Guid interviewerId) : base(id)
        {
            CandidateId = candidateId; Type = type; Round = round;
            ScheduledAt = scheduledAt; InterviewerId = interviewerId;
            Status = "Scheduled"; DurationMinutes = 60;
        }
    }
}
