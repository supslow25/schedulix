using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Schedulix.V2.Shared.Protocol
{
    public static class CommandConstants
    {
        public const string Login = "LOGIN";
        public const string CreateMeeting = "CREATE_MEETING";
        public const string PublishVoting = "PUBLISH_VOTING";
        public const string SubmitVote = "SUBMIT_VOTE";
        public const string CloseVoting = "CLOSE_VOTING";
        public const string Ping = "PING";
        public const string Pong = "PONG";
        public const string ConfirmMeeting = "CONFIRM_MEETING";
        public const string CancelMeeting = "CANCEL_MEETING";
        public const string RescheduleMeeting = "RESCHEDULE_MEETING";
        public const string CompleteMeeting = "COMPLETE_MEETING";
        public const string ArchiveMeeting = "ARCHIVE_MEETING";
        public const string GetMeetings = "GET_MEETINGS";
        public const string GetMeetingSlots = "GET_MEETING_SLOTS";
        public const string RevertToDraft = "REVERT_TO_DRAFT";
        public const string GetMeetingLogs = "GET_MEETING_LOGS";
        public const string UpdateMeeting = "UPDATE_MEETING";
        public const string GetMeetingProposals = "GET_MEETING_PROPOSALS";

    }
}
