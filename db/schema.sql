-- =====================================================================
-- Курсова робота «Інформаційна система музичної школи»
-- Фізичне проектування БД (MS SQL Server). Скрипт згенеровано з моделі
-- EF Core (dotnet ef dbcontext script) і запускається на чистому
-- сервері: створює БД MusicSchoolIS, усі таблиці, ключі, індекси
-- та обмеження цілісності (PK, FK, UNIQUE, CHECK, DEFAULT).
-- Тестові дані: db/seed.sql. Запити: db/queries.sql.
-- =====================================================================
IF DB_ID(N'MusicSchoolIS') IS NULL
    CREATE DATABASE MusicSchoolIS;
GO
USE MusicSchoolIS;
GO

CREATE TABLE [AspNetRoles] (
    [Id] nvarchar(450) NOT NULL,
    [Name] nvarchar(256) NULL,
    [NormalizedName] nvarchar(256) NULL,
    [ConcurrencyStamp] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetRoles] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [AuditLog] (
    [Id] bigint NOT NULL IDENTITY,
    [UserName] nvarchar(256) NOT NULL,
    [Action] varchar(10) NOT NULL,
    [EntityName] nvarchar(100) NOT NULL,
    [EntityId] nvarchar(50) NOT NULL,
    [ChangesJson] nvarchar(max) NULL,
    [CreatedAt] datetime2(0) NOT NULL DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_AuditLog] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_AuditLog_Action] CHECK ([Action] IN ('Create', 'Update', 'Delete'))
);
GO


CREATE TABLE [Classrooms] (
    [Id] int NOT NULL IDENTITY,
    [Number] nvarchar(10) NOT NULL,
    [Capacity] int NOT NULL,
    [HasPiano] bit NOT NULL DEFAULT CAST(0 AS bit),
    CONSTRAINT [PK_Classrooms] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_Classrooms_Capacity] CHECK ([Capacity] BETWEEN 1 AND 100)
);
GO


CREATE TABLE [Departments] (
    [Id] int NOT NULL IDENTITY,
    [Name] nvarchar(50) NOT NULL,
    CONSTRAINT [PK_Departments] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [Instruments] (
    [Id] int NOT NULL IDENTITY,
    [Name] nvarchar(50) NOT NULL,
    [Category] nvarchar(20) NOT NULL,
    [RequiresPiano] bit NOT NULL DEFAULT CAST(0 AS bit),
    CONSTRAINT [PK_Instruments] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_Instruments_Category] CHECK ([Category] IN (N'клавішні', N'струнні', N'духові', N'ударні', N'вокал'))
);
GO


CREATE TABLE [Students] (
    [Id] int NOT NULL IDENTITY,
    [FullName] nvarchar(100) NOT NULL,
    [BirthDate] date NOT NULL,
    [ParentPhone] varchar(13) NOT NULL,
    [EnrollmentDate] date NOT NULL DEFAULT (CAST(GETDATE() AS date)),
    [RowVersion] rowversion NOT NULL,
    CONSTRAINT [PK_Students] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_Students_Age] CHECK ([BirthDate] <= DATEADD(YEAR, -5, [EnrollmentDate]) AND [BirthDate] > DATEADD(YEAR, -19, [EnrollmentDate])),
    CONSTRAINT [CK_Students_Phone] CHECK ([ParentPhone] LIKE '+380[0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9]')
);
GO


CREATE TABLE [AspNetRoleClaims] (
    [Id] int NOT NULL IDENTITY,
    [RoleId] nvarchar(450) NOT NULL,
    [ClaimType] nvarchar(max) NULL,
    [ClaimValue] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetRoleClaims] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AspNetRoleClaims_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE
);
GO


CREATE TABLE [Events] (
    [Id] int NOT NULL IDENTITY,
    [Title] nvarchar(150) NOT NULL,
    [Type] nvarchar(10) NOT NULL,
    [EventDate] datetime2(0) NOT NULL,
    [ClassroomId] int NULL,
    CONSTRAINT [PK_Events] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_Events_Type] CHECK ([Type] IN (N'концерт', N'іспит', N'конкурс')),
    CONSTRAINT [FK_Events_Classrooms] FOREIGN KEY ([ClassroomId]) REFERENCES [Classrooms] ([Id]) ON DELETE SET NULL
);
GO


CREATE TABLE [Teachers] (
    [Id] int NOT NULL IDENTITY,
    [FullName] nvarchar(100) NOT NULL,
    [Phone] varchar(13) NOT NULL,
    [Email] varchar(100) NULL,
    [HireDate] date NOT NULL,
    [Salary] decimal(8,2) NOT NULL,
    [DepartmentId] int NULL,
    [RowVersion] rowversion NOT NULL,
    CONSTRAINT [PK_Teachers] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_Teachers_Email] CHECK ([Email] IS NULL OR [Email] LIKE '%_@_%._%'),
    CONSTRAINT [CK_Teachers_Phone] CHECK ([Phone] LIKE '+380[0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9]'),
    CONSTRAINT [CK_Teachers_Salary] CHECK ([Salary] > 0),
    CONSTRAINT [FK_Teachers_Departments] FOREIGN KEY ([DepartmentId]) REFERENCES [Departments] ([Id]) ON DELETE SET NULL
);
GO


CREATE TABLE [Courses] (
    [Id] int NOT NULL IDENTITY,
    [Name] nvarchar(100) NOT NULL,
    [InstrumentId] int NOT NULL,
    [DurationYears] int NOT NULL,
    [MonthlyFee] decimal(8,2) NOT NULL,
    CONSTRAINT [PK_Courses] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_Courses_Duration] CHECK ([DurationYears] BETWEEN 1 AND 8),
    CONSTRAINT [CK_Courses_Fee] CHECK ([MonthlyFee] >= 0),
    CONSTRAINT [FK_Courses_Instruments] FOREIGN KEY ([InstrumentId]) REFERENCES [Instruments] ([Id]) ON DELETE NO ACTION
);
GO


CREATE TABLE [AspNetUsers] (
    [Id] nvarchar(450) NOT NULL,
    [DisplayName] nvarchar(100) NOT NULL,
    [TeacherId] int NULL,
    [UserName] nvarchar(256) NULL,
    [NormalizedUserName] nvarchar(256) NULL,
    [Email] nvarchar(256) NULL,
    [NormalizedEmail] nvarchar(256) NULL,
    [EmailConfirmed] bit NOT NULL,
    [PasswordHash] nvarchar(max) NULL,
    [SecurityStamp] nvarchar(max) NULL,
    [ConcurrencyStamp] nvarchar(max) NULL,
    [PhoneNumber] nvarchar(max) NULL,
    [PhoneNumberConfirmed] bit NOT NULL,
    [TwoFactorEnabled] bit NOT NULL,
    [LockoutEnd] datetimeoffset NULL,
    [LockoutEnabled] bit NOT NULL,
    [AccessFailedCount] int NOT NULL,
    CONSTRAINT [PK_AspNetUsers] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AspNetUsers_Teachers] FOREIGN KEY ([TeacherId]) REFERENCES [Teachers] ([Id]) ON DELETE SET NULL
);
GO


CREATE TABLE [Enrollments] (
    [Id] int NOT NULL IDENTITY,
    [StudentId] int NOT NULL,
    [CourseId] int NOT NULL,
    [TeacherId] int NULL,
    [StartDate] date NOT NULL,
    [Status] nvarchar(15) NOT NULL DEFAULT N'навчається',
    CONSTRAINT [PK_Enrollments] PRIMARY KEY ([Id]),
    CONSTRAINT [UQ_Enrollments_Id_Student] UNIQUE ([Id], [StudentId]),
    CONSTRAINT [CK_Enrollments_Status] CHECK ([Status] IN (N'навчається', N'завершив', N'призупинено')),
    CONSTRAINT [FK_Enrollments_Courses] FOREIGN KEY ([CourseId]) REFERENCES [Courses] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Enrollments_Students] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_Enrollments_Teachers] FOREIGN KEY ([TeacherId]) REFERENCES [Teachers] ([Id]) ON DELETE SET NULL
);
GO


CREATE TABLE [AspNetUserClaims] (
    [Id] int NOT NULL IDENTITY,
    [UserId] nvarchar(450) NOT NULL,
    [ClaimType] nvarchar(max) NULL,
    [ClaimValue] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetUserClaims] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);
GO


CREATE TABLE [AspNetUserLogins] (
    [LoginProvider] nvarchar(450) NOT NULL,
    [ProviderKey] nvarchar(450) NOT NULL,
    [ProviderDisplayName] nvarchar(max) NULL,
    [UserId] nvarchar(450) NOT NULL,
    CONSTRAINT [PK_AspNetUserLogins] PRIMARY KEY ([LoginProvider], [ProviderKey]),
    CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);
GO


CREATE TABLE [AspNetUserRoles] (
    [UserId] nvarchar(450) NOT NULL,
    [RoleId] nvarchar(450) NOT NULL,
    CONSTRAINT [PK_AspNetUserRoles] PRIMARY KEY ([UserId], [RoleId]),
    CONSTRAINT [FK_AspNetUserRoles_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);
GO


CREATE TABLE [AspNetUserTokens] (
    [UserId] nvarchar(450) NOT NULL,
    [LoginProvider] nvarchar(450) NOT NULL,
    [Name] nvarchar(450) NOT NULL,
    [Value] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY ([UserId], [LoginProvider], [Name]),
    CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);
GO


CREATE TABLE [EventParticipants] (
    [Id] int NOT NULL IDENTITY,
    [EventId] int NOT NULL,
    [StudentId] int NOT NULL,
    [EnrollmentId] int NULL,
    [Piece] nvarchar(150) NULL,
    [Grade] tinyint NULL,
    CONSTRAINT [PK_EventParticipants] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_EventParticipants_Grade] CHECK ([Grade] IS NULL OR [Grade] BETWEEN 1 AND 12),
    CONSTRAINT [FK_EventParticipants_Enrollments] FOREIGN KEY ([EnrollmentId], [StudentId]) REFERENCES [Enrollments] ([Id], [StudentId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_EventParticipants_Events] FOREIGN KEY ([EventId]) REFERENCES [Events] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_EventParticipants_Students] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id]) ON DELETE NO ACTION
);
GO


CREATE TABLE [Lessons] (
    [Id] int NOT NULL IDENTITY,
    [EnrollmentId] int NOT NULL,
    [ClassroomId] int NOT NULL,
    [DayOfWeek] tinyint NOT NULL,
    [StartTime] time(0) NOT NULL,
    [DurationMin] int NOT NULL,
    [RowVersion] rowversion NOT NULL,
    CONSTRAINT [PK_Lessons] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_Lessons_Day] CHECK ([DayOfWeek] BETWEEN 1 AND 7),
    CONSTRAINT [CK_Lessons_Duration] CHECK ([DurationMin] IN (30, 45, 60, 90)),
    CONSTRAINT [CK_Lessons_Time] CHECK ([StartTime] >= '08:00' AND [StartTime] < '20:00' AND DATEADD(MINUTE, [DurationMin], [StartTime]) <= '20:00'),
    CONSTRAINT [FK_Lessons_Classrooms] FOREIGN KEY ([ClassroomId]) REFERENCES [Classrooms] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Lessons_Enrollments] FOREIGN KEY ([EnrollmentId]) REFERENCES [Enrollments] ([Id]) ON DELETE CASCADE
);
GO


CREATE TABLE [Payments] (
    [Id] int NOT NULL IDENTITY,
    [EnrollmentId] int NOT NULL,
    [Amount] decimal(8,2) NOT NULL,
    [PaymentDate] date NOT NULL,
    [PeriodMonth] date NOT NULL,
    [Method] nvarchar(10) NOT NULL,
    CONSTRAINT [PK_Payments] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_Payments_Amount] CHECK ([Amount] > 0),
    CONSTRAINT [CK_Payments_Method] CHECK ([Method] IN (N'готівка', N'картка', N'переказ')),
    CONSTRAINT [CK_Payments_PeriodMonth] CHECK (DAY([PeriodMonth]) = 1),
    CONSTRAINT [FK_Payments_Enrollments] FOREIGN KEY ([EnrollmentId]) REFERENCES [Enrollments] ([Id]) ON DELETE NO ACTION
);
GO


CREATE INDEX [IX_AspNetRoleClaims_RoleId] ON [AspNetRoleClaims] ([RoleId]);
GO


CREATE UNIQUE INDEX [RoleNameIndex] ON [AspNetRoles] ([NormalizedName]) WHERE [NormalizedName] IS NOT NULL;
GO


CREATE INDEX [IX_AspNetUserClaims_UserId] ON [AspNetUserClaims] ([UserId]);
GO


CREATE INDEX [IX_AspNetUserLogins_UserId] ON [AspNetUserLogins] ([UserId]);
GO


CREATE INDEX [IX_AspNetUserRoles_RoleId] ON [AspNetUserRoles] ([RoleId]);
GO


CREATE INDEX [EmailIndex] ON [AspNetUsers] ([NormalizedEmail]);
GO


CREATE UNIQUE INDEX [UQ_AspNetUsers_TeacherId] ON [AspNetUsers] ([TeacherId]) WHERE [TeacherId] IS NOT NULL;
GO


CREATE UNIQUE INDEX [UserNameIndex] ON [AspNetUsers] ([NormalizedUserName]) WHERE [NormalizedUserName] IS NOT NULL;
GO


CREATE INDEX [IX_AuditLog_CreatedAt] ON [AuditLog] ([CreatedAt]);
GO


CREATE UNIQUE INDEX [UQ_Classrooms_Number] ON [Classrooms] ([Number]);
GO


CREATE INDEX [IX_Courses_InstrumentId] ON [Courses] ([InstrumentId]);
GO


CREATE UNIQUE INDEX [UQ_Courses_Name_Instrument] ON [Courses] ([Name], [InstrumentId]);
GO


CREATE UNIQUE INDEX [UQ_Departments_Name] ON [Departments] ([Name]);
GO


CREATE INDEX [IX_Enrollments_CourseId] ON [Enrollments] ([CourseId]);
GO


CREATE INDEX [IX_Enrollments_TeacherId] ON [Enrollments] ([TeacherId]);
GO


CREATE UNIQUE INDEX [UQ_Enrollments_Student_Course] ON [Enrollments] ([StudentId], [CourseId]);
GO


CREATE INDEX [IX_EventParticipants_EnrollmentId_StudentId] ON [EventParticipants] ([EnrollmentId], [StudentId]);
GO


CREATE INDEX [IX_EventParticipants_StudentId] ON [EventParticipants] ([StudentId]);
GO


CREATE UNIQUE INDEX [UQ_EventParticipants_Event_Student] ON [EventParticipants] ([EventId], [StudentId]);
GO


CREATE INDEX [IX_Events_ClassroomId] ON [Events] ([ClassroomId]);
GO


CREATE INDEX [IX_Events_EventDate] ON [Events] ([EventDate]);
GO


CREATE UNIQUE INDEX [UQ_Instruments_Name] ON [Instruments] ([Name]);
GO


CREATE INDEX [IX_Lessons_Day_Time] ON [Lessons] ([DayOfWeek], [StartTime]);
GO


CREATE INDEX [IX_Lessons_EnrollmentId] ON [Lessons] ([EnrollmentId]);
GO


CREATE UNIQUE INDEX [UQ_Lessons_Room_Day_Time] ON [Lessons] ([ClassroomId], [DayOfWeek], [StartTime]);
GO


CREATE INDEX [IX_Payments_PeriodMonth] ON [Payments] ([PeriodMonth]);
GO


CREATE UNIQUE INDEX [UQ_Payments_Enrollment_Month] ON [Payments] ([EnrollmentId], [PeriodMonth]);
GO


CREATE INDEX [IX_Students_FullName] ON [Students] ([FullName]);
GO


CREATE INDEX [IX_Teachers_DepartmentId] ON [Teachers] ([DepartmentId]);
GO


CREATE INDEX [IX_Teachers_FullName] ON [Teachers] ([FullName]);
GO


CREATE UNIQUE INDEX [UQ_Teachers_Email] ON [Teachers] ([Email]) WHERE [Email] IS NOT NULL;
GO


CREATE UNIQUE INDEX [UQ_Teachers_Phone] ON [Teachers] ([Phone]);
GO

-- Історія міграцій: застосунок бачить, що схема актуальна, і не намагається створити її повторно
CREATE TABLE [__EFMigrationsHistory] (
    [MigrationId] nvarchar(150) NOT NULL,
    [ProductVersion] nvarchar(32) NOT NULL,
    CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
);
GO
INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion]) VALUES
    (N'20261204225733_InitialCreate', N'8.0.11'),
    (N'20261205000730_ParticipantEnrollmentAndHistoryProtection', N'8.0.11');
GO
