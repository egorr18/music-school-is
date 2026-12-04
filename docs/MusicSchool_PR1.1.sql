-- ПР 1.1. Варіант 12 — Музична школа
-- Створюємо базу даних MusicSchool
USE master;
GO
CREATE DATABASE MusicSchool;
GO
-- Вибираємо базу даних для подальшої роботи
USE MusicSchool;
GO

-- Створення таблиці Departments (відділи школи)
CREATE TABLE Departments (
    ID   INT PRIMARY KEY,
    Name NVARCHAR(50) NOT NULL UNIQUE
);

-- Створення таблиці Teachers (викладачі)
CREATE TABLE Teachers (
    ID           INT PRIMARY KEY,
    FullName     NVARCHAR(100) NOT NULL,
    Phone        VARCHAR(13)   NOT NULL UNIQUE CHECK (Phone LIKE '+380%'),
    Email        VARCHAR(100)  UNIQUE CHECK (Email LIKE '%_@_%._%'),
    HireDate     DATE          NOT NULL,
    Salary       DECIMAL(8, 2) NOT NULL CHECK (Salary > 0),
    DepartmentID INT,
    FOREIGN KEY (DepartmentID) REFERENCES Departments(ID) ON DELETE SET NULL
);

-- Створення таблиці Instruments (інструменти)
CREATE TABLE Instruments (
    ID       INT PRIMARY KEY,
    Name     NVARCHAR(50) NOT NULL UNIQUE,
    Category NVARCHAR(20) NOT NULL
        CHECK (Category IN (N'клавішні', N'струнні', N'духові', N'ударні', N'вокал'))
);

-- Створення таблиці Courses (навчальні програми)
CREATE TABLE Courses (
    ID            INT PRIMARY KEY,
    Name          NVARCHAR(100) NOT NULL,
    InstrumentID  INT NOT NULL,
    DurationYears INT NOT NULL CHECK (DurationYears BETWEEN 1 AND 8),
    MonthlyFee    DECIMAL(8, 2) NOT NULL CHECK (MonthlyFee >= 0),
    FOREIGN KEY (InstrumentID) REFERENCES Instruments(ID),
    UNIQUE (Name, InstrumentID)
);

-- Створення таблиці Students (учні)
CREATE TABLE Students (
    ID             INT PRIMARY KEY,
    FullName       NVARCHAR(100) NOT NULL,
    BirthDate      DATE NOT NULL,
    ParentPhone    VARCHAR(13) NOT NULL CHECK (ParentPhone LIKE '+380%'),
    EnrollmentDate DATE NOT NULL DEFAULT GETDATE(),
    CHECK (BirthDate < EnrollmentDate)
);

-- Створення таблиці Classrooms (аудиторії)
CREATE TABLE Classrooms (
    ID       INT PRIMARY KEY,
    Number   VARCHAR(10) NOT NULL UNIQUE,
    Capacity INT NOT NULL CHECK (Capacity BETWEEN 1 AND 100),
    HasPiano BIT NOT NULL DEFAULT 0
);

-- Створення таблиці Enrollments (зарахування учня на програму до викладача)
CREATE TABLE Enrollments (
    ID        INT PRIMARY KEY,
    StudentID INT NOT NULL,
    CourseID  INT NOT NULL,
    TeacherID INT,
    StartDate DATE NOT NULL,
    Status    NVARCHAR(15) NOT NULL DEFAULT N'навчається'
        CHECK (Status IN (N'навчається', N'завершив', N'призупинено')),
    FOREIGN KEY (StudentID) REFERENCES Students(ID) ON DELETE CASCADE,
    FOREIGN KEY (CourseID)  REFERENCES Courses(ID),
    FOREIGN KEY (TeacherID) REFERENCES Teachers(ID) ON DELETE SET NULL,
    UNIQUE (StudentID, CourseID)
);

-- Створення таблиці Lessons (розклад занять)
CREATE TABLE Lessons (
    ID           INT PRIMARY KEY,
    EnrollmentID INT NOT NULL,
    ClassroomID  INT NOT NULL,
    DayOfWeek    TINYINT NOT NULL CHECK (DayOfWeek BETWEEN 1 AND 7),
    StartTime    TIME NOT NULL CHECK (StartTime BETWEEN '08:00' AND '20:00'),
    DurationMin  INT NOT NULL CHECK (DurationMin IN (30, 45, 60, 90)),
    FOREIGN KEY (EnrollmentID) REFERENCES Enrollments(ID) ON DELETE CASCADE,
    FOREIGN KEY (ClassroomID)  REFERENCES Classrooms(ID),
    UNIQUE (ClassroomID, DayOfWeek, StartTime)
);

-- Створення таблиці Payments (оплати за навчання)
CREATE TABLE Payments (
    ID           INT PRIMARY KEY,
    EnrollmentID INT NOT NULL,
    Amount       DECIMAL(8, 2) NOT NULL CHECK (Amount > 0),
    PaymentDate  DATE NOT NULL,
    Method       NVARCHAR(10) NOT NULL CHECK (Method IN (N'готівка', N'картка', N'переказ')),
    FOREIGN KEY (EnrollmentID) REFERENCES Enrollments(ID) ON DELETE CASCADE
);
GO

-- Наповнення БД
INSERT INTO Departments (ID, Name) VALUES
(1, N'Фортепіанний відділ'),
(2, N'Струнний відділ'),
(3, N'Відділ духових та ударних інструментів'),
(4, N'Вокальний відділ');

INSERT INTO Teachers (ID, FullName, Phone, Email, HireDate, Salary, DepartmentID) VALUES
(1, N'Коваленко Ірина Петрівна',    '+380671112233', 'kovalenko@musicschool.ua', '2015-09-01', 18500.00, 1),
(2, N'Шевчук Андрій Миколайович',   '+380502223344', 'shevchuk@musicschool.ua',  '2018-09-01', 16200.00, 2),
(3, N'Бондар Олена Василівна',      '+380633334455', 'bondar@musicschool.ua',    '2012-09-01', 19800.00, 4),
(4, N'Мельник Сергій Олегович',     '+380974445566', 'melnyk@musicschool.ua',    '2020-01-15', 15400.00, 3),
(5, N'Ткаченко Наталія Юріївна',    '+380665556677', 'tkachenko@musicschool.ua', '2019-09-01', 17100.00, 1),
(6, N'Олійник Дмитро Ігорович',     '+380936667788', NULL,                       '2022-09-01', 14300.00, 2);

INSERT INTO Instruments (ID, Name, Category) VALUES
(1, N'Фортепіано', N'клавішні'),
(2, N'Скрипка',    N'струнні'),
(3, N'Гітара',     N'струнні'),
(4, N'Флейта',     N'духові'),
(5, N'Барабани',   N'ударні'),
(6, N'Академічний вокал', N'вокал');

INSERT INTO Courses (ID, Name, InstrumentID, DurationYears, MonthlyFee) VALUES
(1, N'Фортепіано. Базовий курс',  1, 7, 1200.00),
(2, N'Скрипка. Базовий курс',     2, 7, 1100.00),
(3, N'Класична гітара',           3, 5, 1000.00),
(4, N'Флейта',                    4, 5,  950.00),
(5, N'Ударні інструменти',        5, 4, 1050.00),
(6, N'Академічний спів',          6, 6, 1150.00),
(7, N'Фортепіано. Підготовчий клас', 1, 1, 800.00);

INSERT INTO Students (ID, FullName, BirthDate, ParentPhone, EnrollmentDate) VALUES
(1, N'Литвиненко Марія',  '2014-03-12', '+380671234567', '2022-09-01'),
(2, N'Гончаренко Максим', '2013-07-25', '+380502345678', '2021-09-01'),
(3, N'Кравець Софія',     '2016-11-02', '+380633456789', '2023-09-01'),
(4, N'Савчук Артем',      '2012-01-19', '+380974567890', '2020-09-01'),
(5, N'Поліщук Анна',      '2015-05-30', '+380665678901', '2024-09-01'),
(6, N'Руденко Богдан',    '2011-09-14', '+380936789012', '2019-09-01'),
(7, N'Захарченко Вероніка','2017-02-08', '+380671357913', '2025-09-01'),
(8, N'Ярошенко Олег',     '2014-12-21', '+380502468024', '2022-09-01');

INSERT INTO Classrooms (ID, Number, Capacity, HasPiano) VALUES
(1, '101', 4,  1),
(2, '102', 4,  1),
(3, '201', 6,  0),
(4, '202', 10, 0),
(5, '301', 30, 1);

INSERT INTO Enrollments (ID, StudentID, CourseID, TeacherID, StartDate, Status) VALUES
(1,  1, 1, 1, '2022-09-01', N'навчається'),
(2,  2, 2, 2, '2021-09-01', N'навчається'),
(3,  3, 7, 5, '2023-09-01', N'завершив'),
(4,  3, 1, 5, '2024-09-01', N'навчається'),
(5,  4, 3, 6, '2020-09-01', N'завершив'),
(6,  5, 6, 3, '2024-09-01', N'навчається'),
(7,  6, 5, 4, '2019-09-01', N'призупинено'),
(8,  7, 7, 1, '2025-09-01', N'навчається'),
(9,  8, 4, 4, '2022-09-01', N'навчається'),
(10, 1, 6, 3, '2023-09-01', N'навчається');

INSERT INTO Lessons (ID, EnrollmentID, ClassroomID, DayOfWeek, StartTime, DurationMin) VALUES
(1,  1, 1, 1, '15:00', 45),
(2,  1, 1, 4, '15:00', 45),
(3,  2, 3, 2, '16:00', 45),
(4,  4, 2, 3, '14:30', 45),
(5,  6, 5, 2, '17:00', 60),
(6,  8, 1, 5, '13:00', 30),
(7,  9, 4, 3, '16:30', 45),
(8, 10, 5, 4, '17:00', 60),
(9,  2, 3, 5, '16:00', 45);

INSERT INTO Payments (ID, EnrollmentID, Amount, PaymentDate, Method) VALUES
(1, 1, 1200.00, '2026-09-05', N'картка'),
(2, 1, 1200.00, '2026-10-04', N'картка'),
(3, 2, 1100.00, '2026-09-07', N'готівка'),
(4, 4, 1200.00, '2026-09-10', N'переказ'),
(5, 6, 1150.00, '2026-09-03', N'картка'),
(6, 8,  800.00, '2026-09-02', N'готівка'),
(7, 9,  950.00, '2026-09-12', N'переказ'),
(8, 10, 1150.00, '2026-09-15', N'картка'),
(9, 6, 1150.00, '2026-10-03', N'картка');
GO
