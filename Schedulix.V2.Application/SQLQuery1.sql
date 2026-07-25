-- 1. Bảng UserAccount (Người dùng)
CREATE TABLE UserAccount (
    UserId INT IDENTITY(1,1) PRIMARY KEY,
    Username NVARCHAR(50) NOT NULL UNIQUE,
    PasswordHash NVARCHAR(255) NOT NULL,
    Email NVARCHAR(100),
    DisplayName NVARCHAR(100),
    CreatedDate DATETIME NOT NULL DEFAULT GETDATE(),
    LastLoginDate DATETIME,
    Status NVARCHAR(20),
    ConcurrencyToken NVARCHAR(100)
);

-- 2. Bảng MeetingState (Trạng thái)
CREATE TABLE MeetingState (
    StateId INT PRIMARY KEY,
    StateName NVARCHAR(50) NOT NULL,
    Description NVARCHAR(255)
);

-- Chèn sẵn 8 trạng thái cố định của hệ thống
INSERT INTO MeetingState (StateId, StateName) VALUES 
(1, 'Draft'), (2, 'Voting'), (3, 'Pending'), (4, 'Confirmed'), 
(5, 'Rescheduled'), (6, 'Cancelled'), (7, 'Completed'), (8, 'Archived');

-- 3. Bảng Meeting (Trung tâm hệ thống)
CREATE TABLE Meeting (
    MeetingId INT IDENTITY(1,1) PRIMARY KEY,
    OwnerId INT NOT NULL FOREIGN KEY REFERENCES UserAccount(UserId),
    Title NVARCHAR(200) NOT NULL,
    Description NVARCHAR(MAX),
    Duration INT NOT NULL, -- Thời lượng phút (kiểu số nguyên)
    Location NVARCHAR(200),
    CandidateStartDate DATETIME,
    CandidateEndDate DATETIME,
    VotingDeadline DATETIME,
    StateId INT NOT NULL FOREIGN KEY REFERENCES MeetingState(StateId),
    CreatedDate DATETIME NOT NULL DEFAULT GETDATE(),
    UpdatedDate DATETIME,
    RowVersion TIMESTAMP -- Cột đặc biệt sinh mảng byte[] tự động để chống ghi đè (Concurrency Control)
);

-- 4. Bảng Participant (Người tham gia)
CREATE TABLE Participant (
    ParticipantId INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(100) NOT NULL,
    Email NVARCHAR(100) NOT NULL,
    CreatedDate DATETIME NOT NULL DEFAULT GETDATE()
);

-- 5. Bảng Participant tham gia Meeting nào
CREATE TABLE MeetingParticipant (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    MeetingId INT NOT NULL FOREIGN KEY REFERENCES Meeting(MeetingId),
    ParticipantId INT NOT NULL FOREIGN KEY REFERENCES Participant(ParticipantId),
    Role NVARCHAR(50),
    JoinedDate DATETIME NOT NULL DEFAULT GETDATE()
);

-- 6. Bảng Vote (Tổng thể 1 lần vote)
CREATE TABLE Vote (
    VoteId INT IDENTITY(1,1) PRIMARY KEY,
    MeetingId INT NOT NULL FOREIGN KEY REFERENCES Meeting(MeetingId),
    ParticipantId INT NOT NULL FOREIGN KEY REFERENCES Participant(ParticipantId),
    SubmittedTime DATETIME NOT NULL DEFAULT GETDATE(),
    UpdatedTime DATETIME,
    RowVersion TIMESTAMP
);

-- 7. Bảng TimeSlot (Các ô thời gian)
CREATE TABLE TimeSlot (
    SlotId INT IDENTITY(1,1) PRIMARY KEY,
    MeetingId INT NOT NULL FOREIGN KEY REFERENCES Meeting(MeetingId),
    StartTime DATETIME NOT NULL,
    EndTime DATETIME NOT NULL
);

-- 8. Bảng VoteDetail (Chi tiết vote từng ô thời gian)
CREATE TABLE VoteDetail (
    VoteDetailId INT IDENTITY(1,1) PRIMARY KEY,
    VoteId INT NOT NULL FOREIGN KEY REFERENCES Vote(VoteId),
    SlotId INT NOT NULL FOREIGN KEY REFERENCES TimeSlot(SlotId),
    Availability INT NOT NULL -- 2: Available, 1: If Needed, 0: Busy
);

-- 9. Các bảng lưu trữ, lịch sử, hệ thống
CREATE TABLE ScheduleProposal (
    ProposalId INT IDENTITY(1,1) PRIMARY KEY,
    MeetingId INT NOT NULL FOREIGN KEY REFERENCES Meeting(MeetingId),
    StartTime DATETIME NOT NULL,
    EndTime DATETIME NOT NULL,
    TotalScore INT NOT NULL,
    Rank INT NOT NULL,
    CreatedDate DATETIME NOT NULL DEFAULT GETDATE()
);

CREATE TABLE AuditLog (
    AuditId INT IDENTITY(1,1) PRIMARY KEY,
    MeetingId INT NOT NULL FOREIGN KEY REFERENCES Meeting(MeetingId),
    OldState NVARCHAR(50),
    NewState NVARCHAR(50),
    Action NVARCHAR(100),
    PerformedBy INT,
    CreatedDate DATETIME NOT NULL DEFAULT GETDATE()
);

CREATE TABLE Session (
    SessionId INT IDENTITY(1,1) PRIMARY KEY,
    UserId INT FOREIGN KEY REFERENCES UserAccount(UserId),
    AccessToken NVARCHAR(255),
    ClientType NVARCHAR(20),
    CreatedTime DATETIME NOT NULL DEFAULT GETDATE(),
    LastHeartbeat DATETIME,
    ExpiredTime DATETIME,
    Status NVARCHAR(20)
);

CREATE TABLE SystemLog (
    LogId INT IDENTITY(1,1) PRIMARY KEY,
    Level NVARCHAR(20),
    Message NVARCHAR(MAX),
    Exception NVARCHAR(MAX),
    StackTrace NVARCHAR(MAX),
    CreatedDate DATETIME NOT NULL DEFAULT GETDATE(),
    MachineName NVARCHAR(100),
    ServiceName NVARCHAR(100)
);




--seed data
INSERT INTO UserAccount (Username, PasswordHash, DisplayName) 
VALUES ('admin', '123456', 'System Admin');

INSERT INTO TimeSlot (MeetingId, StartTime, EndTime) 
VALUES 
(1, '2026-07-26 08:00', '2026-07-26 09:00'),
(1, '2026-07-26 09:00', '2026-07-26 10:00');