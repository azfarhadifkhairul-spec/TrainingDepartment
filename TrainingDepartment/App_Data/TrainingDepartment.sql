/* ============================================================================
   Seri Harmoni Convention and Leisure Centre
   Training Department - Shared Database Script
   ----------------------------------------------------------------------------
   Scope 13 : Training Department
   Modules  : Training Session Management (Module 2 - complete)
              Participant Record Management (Module 3 - complete)
   Shared   : Staff login, training courses and the attendance table needed
              for integration with the other modules.

   The application runs this script automatically on first start when the
   database does not exist yet. It can also be run manually against an empty
   SQL Server / LocalDB database. Every batch is safe to re-run.
   ============================================================================ */

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

/* ---------------------------------------------------------------------------
   1. Staff login (shared by every module)
   --------------------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.StaffUsers', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.StaffUsers
    (
        UserID       INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_StaffUsers PRIMARY KEY,
        Username     NVARCHAR(50)  NOT NULL CONSTRAINT UQ_StaffUsers_Username UNIQUE,
        PasswordHash NVARCHAR(256) NOT NULL,
        FullName     NVARCHAR(100) NOT NULL,
        Role         NVARCHAR(50)  NOT NULL,
        IsActive     BIT           NOT NULL CONSTRAINT DF_StaffUsers_IsActive DEFAULT (1),
        CreatedAt    DATETIME2(0)  NOT NULL CONSTRAINT DF_StaffUsers_CreatedAt DEFAULT (SYSDATETIME())
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.StaffUsers)
BEGIN
    INSERT INTO dbo.StaffUsers (Username, PasswordHash, FullName, Role, IsActive)
    VALUES
        (N'admin', N'100000.STRofZDYuWxinEJdSMnO/A==.G6DZjCwFenAHtVroUoZaOZ0mu8Po8WM7ZZEQXdK4azs=', N'Ahmad Zaki bin Osman', N'Training Manager', 1),
        (N'nurul', N'100000.I2C8bKwmOysu61xUr1fdLA==.whMKLLeVzryoqSAS+DUhMcVYNzrV9egftAemYt1E718=', N'Nurul Izzati binti Hassan', N'Training Officer', 1);
END
GO

/* ---------------------------------------------------------------------------
   2. Training courses (Module 1 - Training Course Management)
   --------------------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.TrainingCourse', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TrainingCourse
    (
        CourseID      INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_TrainingCourse PRIMARY KEY,
        CourseCode    VARCHAR(20)   NOT NULL CONSTRAINT UQ_TrainingCourse_Code UNIQUE,
        CourseTitle   NVARCHAR(120) NOT NULL,
        Category      NVARCHAR(50)  NOT NULL,
        DurationHours DECIMAL(5,1)  NOT NULL CONSTRAINT CK_TrainingCourse_Hours CHECK (DurationHours > 0),
        Description   NVARCHAR(300) NULL,
        IsActive      BIT           NOT NULL CONSTRAINT DF_TrainingCourse_IsActive DEFAULT (1),
        CreatedAt     DATETIME2(0)  NOT NULL CONSTRAINT DF_TrainingCourse_CreatedAt DEFAULT (SYSDATETIME())
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.TrainingCourse)
BEGIN
    INSERT INTO dbo.TrainingCourse (CourseCode, CourseTitle, Category, DurationHours, Description)
    VALUES
        ('TC-101', N'Data Analytics with Power BI', N'Digital Skills', 14.0, N'Build interactive dashboards and turn business data into clear decisions.'),
        ('TC-102', N'Project Management Fundamentals', N'Professional Development', 16.0, N'Plan, track and deliver projects using practical tools and a simple governance workflow.'),
        ('TC-103', N'Customer Experience Excellence', N'Service Excellence', 8.0, N'Handle customer conversations with empathy, structure and service recovery techniques.'),
        ('TC-104', N'Occupational Safety & Health Essentials', N'Compliance', 8.0, N'Everyday workplace safety, hazard awareness and incident reporting essentials.'),
        ('TC-105', N'Digital Marketing Strategy', N'Digital Skills', 12.0, N'Plan content, measure campaigns and build a practical digital marketing roadmap.');
END
GO

/* ---------------------------------------------------------------------------
   3. Training sessions (Module 2 - Training Session Management)
      Dates are seeded relative to today so the early-bird rule can always be
      demonstrated. TS-001 has a closed early-bird window; TS-006 is full.
   --------------------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.TrainingSession', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TrainingSession
    (
        SessionID         INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_TrainingSession PRIMARY KEY,
        SessionCode       VARCHAR(20)   NOT NULL CONSTRAINT UQ_TrainingSession_Code UNIQUE,
        CourseID          INT           NOT NULL,
        TrainerName       NVARCHAR(100) NOT NULL,
        Venue             NVARCHAR(100) NOT NULL,
        StartDate         DATE          NOT NULL,
        EndDate           DATE          NOT NULL,
        StartTime         TIME(0)       NOT NULL,
        EndTime           TIME(0)       NOT NULL,
        Capacity          INT           NOT NULL CONSTRAINT CK_TrainingSession_Capacity CHECK (Capacity BETWEEN 1 AND 500),
        Fee               DECIMAL(10,2) NOT NULL CONSTRAINT CK_TrainingSession_Fee CHECK (Fee >= 0),
        EarlyBirdDeadline DATE          NULL,
        Status            VARCHAR(20)   NOT NULL CONSTRAINT DF_TrainingSession_Status DEFAULT ('Open'),
        CreatedAt         DATETIME2(0)  NOT NULL CONSTRAINT DF_TrainingSession_CreatedAt DEFAULT (SYSDATETIME()),
        CONSTRAINT FK_TrainingSession_Course FOREIGN KEY (CourseID) REFERENCES dbo.TrainingCourse (CourseID),
        CONSTRAINT CK_TrainingSession_Dates CHECK (EndDate >= StartDate),
        CONSTRAINT CK_TrainingSession_Status CHECK (Status IN ('Open', 'Closed', 'Completed', 'Cancelled'))
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.TrainingSession)
BEGIN
    DECLARE @Today DATE = CAST(GETDATE() AS DATE);

    INSERT INTO dbo.TrainingSession (SessionCode, CourseID, TrainerName, Venue, StartDate, EndDate, StartTime, EndTime, Capacity, Fee, EarlyBirdDeadline, Status)
    SELECT N'TS-001', CourseID, N'Dr. Farah Nabila', N'Dewan Melati', DATEADD(DAY, 12, @Today), DATEADD(DAY, 13, @Today), '09:00', '17:00', 20, 850.00, DATEADD(DAY, -3, @Today), 'Open'
    FROM dbo.TrainingCourse WHERE CourseCode = 'TC-101';

    INSERT INTO dbo.TrainingSession (SessionCode, CourseID, TrainerName, Venue, StartDate, EndDate, StartTime, EndTime, Capacity, Fee, EarlyBirdDeadline, Status)
    SELECT N'TS-002', CourseID, N'Dr. Farah Nabila', N'Lab Digital 2', DATEADD(DAY, 40, @Today), DATEADD(DAY, 41, @Today), '09:00', '17:00', 16, 850.00, DATEADD(DAY, 21, @Today), 'Open'
    FROM dbo.TrainingCourse WHERE CourseCode = 'TC-101';

    INSERT INTO dbo.TrainingSession (SessionCode, CourseID, TrainerName, Venue, StartDate, EndDate, StartTime, EndTime, Capacity, Fee, EarlyBirdDeadline, Status)
    SELECT N'TS-003', CourseID, N'Mohd Hafizuddin', N'Bilik Seminar Anggerik', DATEADD(DAY, 20, @Today), DATEADD(DAY, 21, @Today), '09:00', '17:00', 25, 1200.00, DATEADD(DAY, 6, @Today), 'Open'
    FROM dbo.TrainingCourse WHERE CourseCode = 'TC-102';

    INSERT INTO dbo.TrainingSession (SessionCode, CourseID, TrainerName, Venue, StartDate, EndDate, StartTime, EndTime, Capacity, Fee, EarlyBirdDeadline, Status)
    SELECT N'TS-004', CourseID, N'Aina Sofea', N'Dewan Kenanga', DATEADD(DAY, 30, @Today), DATEADD(DAY, 30, @Today), '09:00', '17:00', 12, 480.00, DATEADD(DAY, 10, @Today), 'Open'
    FROM dbo.TrainingCourse WHERE CourseCode = 'TC-103';

    INSERT INTO dbo.TrainingSession (SessionCode, CourseID, TrainerName, Venue, StartDate, EndDate, StartTime, EndTime, Capacity, Fee, EarlyBirdDeadline, Status)
    SELECT N'TS-005', CourseID, N'Capt. Rizalman Yusof', N'Bilik Latihan Siri 1', DATEADD(DAY, 55, @Today), DATEADD(DAY, 55, @Today), '09:00', '17:00', 30, 390.00, DATEADD(DAY, 25, @Today), 'Open'
    FROM dbo.TrainingCourse WHERE CourseCode = 'TC-104';

    INSERT INTO dbo.TrainingSession (SessionCode, CourseID, TrainerName, Venue, StartDate, EndDate, StartTime, EndTime, Capacity, Fee, EarlyBirdDeadline, Status)
    SELECT N'TS-006', CourseID, N'Nadia Izzati', N'Dewan Melati', DATEADD(DAY, 9, @Today), DATEADD(DAY, 10, @Today), '09:00', '17:00', 3, 650.00, DATEADD(DAY, 1, @Today), 'Open'
    FROM dbo.TrainingCourse WHERE CourseCode = 'TC-105';

    INSERT INTO dbo.TrainingSession (SessionCode, CourseID, TrainerName, Venue, StartDate, EndDate, StartTime, EndTime, Capacity, Fee, EarlyBirdDeadline, Status)
    SELECT N'TS-007', CourseID, N'Capt. Rizalman Yusof', N'Bilik Latihan Siri 1', DATEADD(DAY, -20, @Today), DATEADD(DAY, -20, @Today), '09:00', '17:00', 20, 390.00, DATEADD(DAY, -30, @Today), 'Completed'
    FROM dbo.TrainingCourse WHERE CourseCode = 'TC-104';
END
GO

/* ---------------------------------------------------------------------------
   4. Participant records (Module 3 - Participant Record Management)
      NetFee and OutstandingBalance are stored results of FeeCalculator so the
      record keeps the fee snapshot that applied when it was registered.
   --------------------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.Participant', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Participant
    (
        ParticipantID      INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Participant PRIMARY KEY,
        RegistrationNo     VARCHAR(40)   NOT NULL CONSTRAINT UQ_Participant_RegistrationNo UNIQUE,
        FullName           NVARCHAR(100) NOT NULL,
        ICNumber           VARCHAR(14)   NOT NULL,
        Email              NVARCHAR(120) NOT NULL,
        Phone              VARCHAR(20)   NOT NULL,
        Organisation       NVARCHAR(100) NULL,
        ParticipantType    VARCHAR(20)   NOT NULL,
        SessionID          INT           NOT NULL,
        RegistrationDate   DATE          NOT NULL,
        BaseFee            DECIMAL(10,2) NOT NULL,
        EarlyBirdDiscount  DECIMAL(10,2) NOT NULL CONSTRAINT DF_Participant_EarlyBird DEFAULT (0),
        CorporateDiscount  DECIMAL(10,2) NOT NULL CONSTRAINT DF_Participant_Corporate DEFAULT (0),
        NetFee             DECIMAL(10,2) NOT NULL,
        AmountPaid         DECIMAL(10,2) NOT NULL CONSTRAINT DF_Participant_AmountPaid DEFAULT (0),
        OutstandingBalance DECIMAL(10,2) NOT NULL,
        PaymentStatus      VARCHAR(20)   NOT NULL,
        RegistrationStatus VARCHAR(20)   NOT NULL CONSTRAINT DF_Participant_RegStatus DEFAULT ('Active'),
        Remarks            NVARCHAR(300) NULL,
        CreatedAt          DATETIME2(0)  NOT NULL CONSTRAINT DF_Participant_CreatedAt DEFAULT (SYSDATETIME()),
        UpdatedAt          DATETIME2(0)  NOT NULL CONSTRAINT DF_Participant_UpdatedAt DEFAULT (SYSDATETIME()),
        CONSTRAINT FK_Participant_Session FOREIGN KEY (SessionID) REFERENCES dbo.TrainingSession (SessionID),
        CONSTRAINT UQ_Participant_Session_IC UNIQUE (SessionID, ICNumber),
        CONSTRAINT CK_Participant_Type CHECK (ParticipantType IN ('Individual', 'Corporate', 'Government', 'Student')),
        CONSTRAINT CK_Participant_RegStatus CHECK (RegistrationStatus IN ('Active', 'Waitlisted', 'Cancelled')),
        CONSTRAINT CK_Participant_PaymentStatus CHECK (PaymentStatus IN ('Unpaid', 'Partial', 'Paid')),
        CONSTRAINT CK_Participant_FeeMath CHECK
        (
            BaseFee >= 0 AND EarlyBirdDiscount >= 0 AND CorporateDiscount >= 0
            AND NetFee = BaseFee - EarlyBirdDiscount - CorporateDiscount
            AND AmountPaid >= 0 AND AmountPaid <= NetFee
            AND OutstandingBalance = NetFee - AmountPaid
        )
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Participant)
BEGIN
    DECLARE @Today DATE = CAST(GETDATE() AS DATE);

    INSERT INTO dbo.Participant
    (
        RegistrationNo, FullName, ICNumber, Email, Phone, Organisation, ParticipantType,
        SessionID, RegistrationDate, BaseFee, EarlyBirdDiscount, CorporateDiscount,
        NetFee, AmountPaid, OutstandingBalance, PaymentStatus, RegistrationStatus, Remarks
    )
    SELECT
        v.TempRegNo, v.FullName, v.ICNumber, v.Email, v.Phone, v.Organisation, v.ParticipantType,
        s.SessionID, v.RegistrationDate, v.BaseFee, v.EarlyBirdDiscount, v.CorporateDiscount,
        v.NetFee, v.AmountPaid, v.OutstandingBalance, v.PaymentStatus, v.RegistrationStatus, v.Remarks
    FROM
    (
        VALUES
        -- TS-001 : early-bird deadline already closed. First four registered before it.
        ('TMP-020414-10-1022', N'Aisyah Nur binti Rahman',      '020414-10-1022', N'aisyah.rahman@example.com',   '012-3456789',  NULL                                  , 'Individual',  'TS-001', DATEADD(DAY, -9,  @Today), 850.00,  85.00, 0.00,  765.00,  765.00, 0.00,   'Paid',    'Active',     N'First-time participant.'),
        ('TMP-010228-14-0733', N'Muhammad Danial bin Ismail',   '010228-14-0733', N'danial.ismail@example.com',  '013-4567890',  N'Petronas Dagangan Berhad'           , 'Corporate', 'TS-001', DATEADD(DAY, -5,  @Today), 850.00,  85.00, 42.50, 722.50,  400.00, 322.50, 'Partial', 'Active',     N'Balance to be settled before the session starts.'),
        ('TMP-990812-10-0871', N'Tan Wei Ming',                 '990812-10-0871', N'weiming.tan@example.com',    '016-7891234',  N'TechNova Solutions Sdn Bhd'         , 'Corporate', 'TS-001', DATEADD(DAY, -8,  @Today), 850.00,  85.00, 42.50, 722.50,  722.50, 0.00,   'Paid',    'Active',     NULL),
        ('TMP-031120-06-0442', N'Nurul Huda binti Kamal',       '031120-06-0442', N'nurul.huda@example.com',     '019-2345678',  N'Universiti Malaysia Pahang'         , 'Student',   'TS-001', DATEADD(DAY, -1,  @Today), 850.00,  0.00,  0.00,  850.00,  0.00,   850.00, 'Unpaid',  'Active',     N'Registered after the early-bird deadline.'),
        ('TMP-000105-10-1527', N'Arvind Krishnan',              '000105-10-1527', N'arvind.k@example.com',       '011-22334455', N'Krishnan & Associates'              , 'Corporate', 'TS-001', DATEADD(DAY, -2,  @Today), 850.00,  0.00,  42.50, 807.50,  500.00, 307.50, 'Partial', 'Active',     NULL),

        -- TS-006 : capacity 3, three active participants and one on the waiting list.
        ('TMP-980703-03-0568', N'Siti Aminah binti Zulkifli',   '980703-03-0568', N'siti.aminah@example.com',    '012-9876543',  N'Global Synergy Sdn Bhd'             , 'Corporate', 'TS-006', DATEADD(DAY, -2,  @Today), 650.00,  65.00, 32.50, 552.50,  552.50, 0.00,   'Paid',    'Active',     NULL),
        ('TMP-021019-10-1244', N'Lim Jia Hui',                  '021019-10-1244', N'jia.hui@example.com',        '016-5557788',  N'Kolej Profesional MARA'             , 'Student',   'TS-006', DATEADD(DAY, -1,  @Today), 650.00,  65.00, 0.00,  585.00,  300.00, 285.00, 'Partial', 'Active',     NULL),
        ('TMP-000911-14-0315', N'Harith Aiman bin Roslan',      '000911-14-0315', N'harith.aiman@example.com',   '017-6677889',  NULL                                  , 'Individual','TS-006', DATEADD(DAY, -4,  @Today), 650.00,  65.00, 0.00,  585.00,  0.00,   585.00, 'Unpaid',  'Active',     NULL),
        ('TMP-970522-10-0688', N'Farhana binti Osman',          '970522-10-0688', N'farhana.osman@example.com',  '013-2223344',  N'Seri Harmoni Ventures Sdn Bhd'      , 'Corporate', 'TS-006', DATEADD(DAY, -1,  @Today), 650.00,  65.00, 32.50, 552.50,  0.00,   552.50, 'Unpaid',  'Waitlisted', N'Session is full - placed on the waiting list.'),

        -- TS-003 : includes one cancelled record.
        ('TMP-950130-10-1120', N'Kavitha Suresh',               '950130-10-1120', N'kavitha.suresh@example.com', '012-8889900',  N'Apex Engineering Sdn Bhd'           , 'Corporate', 'TS-003', DATEADD(DAY, -4,  @Today), 1200.00, 120.00, 60.00, 1020.00, 1020.00, 0.00,  'Paid',    'Active',     NULL),
        ('TMP-011231-11-0457', N'Wan Muhammad Afiq',            '011231-11-0457', N'wan.afiq@example.com',       '019-7776655',  N'Jabatan Kerja Raya Pahang'          , 'Government','TS-003', DATEADD(DAY, -2,  @Today), 1200.00, 120.00, 0.00,  1080.00, 500.00, 580.00, 'Partial', 'Active',     NULL),
        ('TMP-960608-06-0224', N'Chong Mei Ling',               '960608-06-0224', N'meiling.chong@example.com',  '016-3334455',  NULL                                  , 'Individual','TS-003', DATEADD(DAY, -1,  @Today), 1200.00, 120.00, 0.00,  1080.00, 1080.00, 0.00,  'Paid',    'Active',     NULL),
        ('TMP-020506-10-0158', N'Amirul Asyraf bin Ibrahim',    '020506-10-0158', N'amirul.asyraf@example.com',  '013-7778899',  NULL                                  , 'Individual','TS-003', DATEADD(DAY, -5,  @Today), 1200.00, 120.00, 0.00,  1080.00, 0.00,   1080.00,'Unpaid',  'Cancelled',  N'Withdrawn due to work commitment.'),

        -- TS-004
        ('TMP-000321-10-0786', N'Nurfarahin binti Azman',       '000321-10-0786', N'nurfarahin.azman@example.com','013-9090909', N'Hospital Tengku Ampuan Afzan'        , 'Corporate', 'TS-004', DATEADD(DAY, -3,  @Today), 480.00,  48.00, 24.00, 408.00,  200.00, 208.00, 'Partial', 'Active',     NULL),
        ('TMP-880415-06-0512', N'Zulkifli bin Hassan',          '880415-06-0512', N'zulkifli.hassan@example.com', '012-1239876', NULL                                  , 'Individual','TS-004', DATEADD(DAY, -2,  @Today), 480.00,  48.00, 0.00,  432.00,  432.00, 0.00,   'Paid',    'Active',     NULL),

        -- TS-002 and TS-005
        ('TMP-030727-10-0942', N'Priya Nair',                   '030727-10-0942', N'priya.nair@example.com',     '017-3344556',  N'Universiti Tenaga Nasional'         , 'Student',   'TS-002', DATEADD(DAY, -1,  @Today), 850.00,  85.00, 0.00,  765.00,  0.00,   765.00, 'Unpaid',  'Active',     NULL),
        ('TMP-940210-14-0277', N'Mohd Syafiq bin Aziz',         '940210-14-0277', N'syafiq.aziz@example.com',    '011-99887766', N'Majlis Bandaraya Kuantan'           , 'Government','TS-005', DATEADD(DAY, -2,  @Today), 390.00,  39.00, 0.00,  351.00,  351.00, 0.00,   'Paid',    'Active',     NULL),

        -- TS-007 : completed session, used to demonstrate linked attendance records.
        ('TMP-850909-06-0344', N'Noraini binti Mat Salleh',     '850909-06-0344', N'noraini.matsalleh@example.com','019-5556677', NULL                                  , 'Individual','TS-007', DATEADD(DAY, -35, @Today), 390.00, 39.00, 0.00, 351.00, 351.00, 0.00, 'Paid', 'Active', N'Completed the OSH Essentials refresher.')
    ) AS v
    (
        TempRegNo, FullName, ICNumber, Email, Phone, Organisation, ParticipantType,
        SessionCode, RegistrationDate, BaseFee, EarlyBirdDiscount, CorporateDiscount,
        NetFee, AmountPaid, OutstandingBalance, PaymentStatus, RegistrationStatus, Remarks
    )
    INNER JOIN dbo.TrainingSession s ON s.SessionCode = v.SessionCode;

    /* Turn the temporary keys into the real, human-readable registration numbers. */
    UPDATE dbo.Participant
    SET RegistrationNo = 'PR-' + CAST(YEAR(RegistrationDate) AS VARCHAR(4)) + '-' + RIGHT('0000' + CAST(ParticipantID AS VARCHAR(10)), 4)
    WHERE RegistrationNo LIKE 'TMP-%';
END
GO

/* ---------------------------------------------------------------------------
   5. Attendance records (Module 4 - Attendance Record Management)
      Participant deletion cascades to this table so a removed participant
      never leaves orphaned attendance rows.
   --------------------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.AttendanceRecord', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AttendanceRecord
    (
        AttendanceID     INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_AttendanceRecord PRIMARY KEY,
        ParticipantID    INT           NOT NULL,
        SessionID        INT           NOT NULL,
        AttendanceDate   DATE          NULL,
        AttendanceStatus VARCHAR(20)   NOT NULL CONSTRAINT DF_AttendanceRecord_Status DEFAULT ('Pending'),
        Remarks          NVARCHAR(200) NULL,
        CreatedAt        DATETIME2(0)  NOT NULL CONSTRAINT DF_AttendanceRecord_CreatedAt DEFAULT (SYSDATETIME()),
        CONSTRAINT FK_AttendanceRecord_Participant FOREIGN KEY (ParticipantID) REFERENCES dbo.Participant (ParticipantID) ON DELETE CASCADE,
        CONSTRAINT FK_AttendanceRecord_Session FOREIGN KEY (SessionID) REFERENCES dbo.TrainingSession (SessionID),
        CONSTRAINT CK_AttendanceRecord_Status CHECK (AttendanceStatus IN ('Present', 'Absent', 'Excused', 'Pending'))
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.AttendanceRecord)
BEGIN
    DECLARE @Today DATE = CAST(GETDATE() AS DATE);

    INSERT INTO dbo.AttendanceRecord (ParticipantID, SessionID, AttendanceDate, AttendanceStatus, Remarks)
    SELECT p.ParticipantID, p.SessionID, DATEADD(DAY, -20, @Today), 'Present', N'Completed the full-day refresher.'
    FROM dbo.Participant p
    INNER JOIN dbo.TrainingSession s ON s.SessionID = p.SessionID
    WHERE p.ICNumber = '850909-06-0344' AND s.SessionCode = 'TS-007';
END
GO
