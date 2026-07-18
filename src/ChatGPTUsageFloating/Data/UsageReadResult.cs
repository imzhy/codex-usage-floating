using System;
using ChatGPTUsageFloating.Domain;

namespace ChatGPTUsageFloating.Data
{
    public enum UsageReadStatus
    {
        Waiting = 0,
        Success = 1,
        NotSignedIn = 2,
        NetworkError = 3,
        Unavailable = 4
    }

    public sealed class UsageReadResult
    {
        private static readonly UsageReadResult WaitingResult =
            new UsageReadResult(UsageReadStatus.Waiting, null);

        private UsageReadResult(UsageReadStatus status, UsageSnapshot snapshot)
        {
            Status = status;
            Snapshot = snapshot;
        }

        public UsageReadStatus Status { get; private set; }

        public UsageSnapshot Snapshot { get; private set; }

        public static UsageReadResult Waiting
        {
            get { return WaitingResult; }
        }

        public static UsageReadResult Success(UsageSnapshot snapshot)
        {
            if (snapshot == null)
                throw new ArgumentNullException("snapshot");
            return new UsageReadResult(UsageReadStatus.Success, snapshot);
        }

        public static UsageReadResult Failure(UsageReadStatus status)
        {
            if (status == UsageReadStatus.Success || status == UsageReadStatus.Waiting)
                throw new ArgumentException("A failure result requires a failure status.", "status");
            return new UsageReadResult(status, null);
        }
    }
}
