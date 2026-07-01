-- 1. Справочник настроек  лимитов
CREATE TABLE UserLimits (
    UserId VARCHAR(50) PRIMARY KEY,
    MaxBackgroundTasks INT NOT NULL DEFAULT 1, -- Максимальное количество фоновых заданий
    Direction VARCHAR(20) NOT NULL,            -- Направление (Internal/External)
    MaxXmlRows INT NOT NULL                    -- Количество строк XML пакета
);

-- 2. Таблица входящих пакетов (ВходящиеПакеты)
CREATE TABLE IncomingPackets (
    TaskId VARCHAR(36) PRIMARY KEY,            -- Уникальный TASKID (Guid)
    UserId VARCHAR(50) NOT NULL,
    PayloadData TEXT NOT NULL,                 -- Содержимое пакета (XML)
    CreatedAt DATETIME NOT NULL DEFAULT GETDATE(),
    
    FOREIGN KEY (UserId) REFERENCES UserLimits(UserId)
);

-- 3. Таблица экспортных пакетов (ИсходящиеПакеты)
CREATE TABLE ExportPackets (
    TaskId VARCHAR(36) PRIMARY KEY,
    UserId VARCHAR(50) NOT NULL,
    PacketNumber INT NOT NULL,                 -- Номер пакета
    ContentData TEXT NOT NULL,                 -- Готовый XML к передаче
    IsSent BIT NOT NULL DEFAULT 0,             -- Отправлен (Булево)
    ProcessedAt DATETIME NULL,
    
    FOREIGN KEY (TaskId) REFERENCES IncomingPackets(TaskId)
);

-- 4. Таблица ошибок
CREATE TABLE PacketErrors (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    TaskId VARCHAR(36) NOT NULL,
    SequenceNumber INT NOT NULL,               -- Номер по порядку
    ErrorMessage VARCHAR(500) NOT NULL,        -- Текст ошибки
    ErrorCode VARCHAR(10) NOT NULL,            -- Код ошибки
    
    FOREIGN KEY (TaskId) REFERENCES IncomingPackets(TaskId)
);

-- Индекс для быстрой проверки активных заданий пользователя (Шаг 1 по схеме)[cite: 1]
CREATE INDEX IX_IncomingPackets_UserId ON IncomingPackets(UserId);