using System;
using System.Collections.Generic;

namespace Schedulix.V2.Shared.DTOs
{
    public record CreateMeetingRequest(int OwnerId, string Title, string Description, int Duration, string Location, List<DateTime> CandidateStartTimes, DateTime VotingDeadline);
    public record CreateMeetingResponse(bool Success, string Message, int? MeetingId, string? State);
    public record PublishVotingRequest(int MeetingId, int UserId);
    public record PublishVotingResponse(bool Success, string Message, string? MeetingUrl);

    // Đã chỉnh sửa: Dùng List<DateTime> cho dễ map với giao diện Web
    public record SubmitVoteRequest(int MeetingId, string ParticipantName, string ParticipantEmail, List<DateTime> SelectedSlots);
    public record SubmitVoteResponse(bool Success, string Message);

    public record ProposalDto(int Rank, DateTime StartTime, DateTime EndTime, int TotalScore);
    public record CloseVotingRequest(int MeetingId, int UserId);
    public record CloseVotingResponse(bool Success, string Message, List<ProposalDto>? TopProposals);
    public record ConfirmMeetingRequest(int MeetingId, int ProposalId, int UserId);
    public record ConfirmMeetingResponse(bool Success, string Message);
    public record CancelMeetingRequest(int MeetingId, int UserId);
    public record CancelMeetingResponse(bool Success, string Message);
    public record RescheduleMeetingRequest(int MeetingId, int UserId);
    public record RescheduleMeetingResponse(bool Success, string Message);
    public record CompleteMeetingRequest(int MeetingId, int UserId);
    public record CompleteMeetingResponse(bool Success, string Message);
    public record ArchiveMeetingRequest(int MeetingId, int UserId);
    public record ArchiveMeetingResponse(bool Success, string Message);
    public record MeetingDto(int MeetingId, string Title, string StateName, DateTime CreatedDate);
    public record GetMeetingsRequest(int OwnerId);
    public record GetMeetingsResponse(bool Success, string Message, List<MeetingDto>? Meetings);
    public record GetMeetingSlotsRequest(int MeetingId);

    // Đã chỉnh sửa: Thêm Title và Description để Web có cái hiển thị
    public record GetMeetingSlotsResponse(bool Success, string Message, List<DateTime>? Slots, string? MeetingTitle, string? MeetingDescription, string? StateName, DateTime? ConfirmedTime = null, int? Duration = null,
    string? Location = null,
    DateTime? VotingDeadline = null);
    public record RevertToDraftRequest(int MeetingId, int UserId);
    public record RevertToDraftResponse(bool Success, string Message);

    // Gói dữ liệu 1 dòng lịch sử
    public record AuditLogDto(string Action, string OldState, string NewState, DateTime CreatedDate);

    // Request / Response lấy danh sách lịch sử
    public record GetMeetingLogsRequest(int MeetingId);
    public record GetMeetingLogsResponse(bool Success, string Message, List<AuditLogDto>? Logs);
    public record UpdateMeetingRequest(
    int MeetingId, int UserId, string Title, string Description,
    int Duration, string Location, List<DateTime> CandidateStartTimes, DateTime VotingDeadline);

    public record UpdateMeetingResponse(bool Success, string Message);
    public record GetMeetingProposalsRequest(int MeetingId);
    public record GetMeetingProposalsResponse(bool Success, string Message, List<ProposalDto>? Proposals);
}