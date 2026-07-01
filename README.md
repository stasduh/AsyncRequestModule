# Async Enterprise Request Processing Module

A high-performance, asynchronous, fault-tolerant request processing engine designed to handle heavy data export operations. This module decouples incoming API requests from long-running background generation tasks using an event-driven database queue approach.

Originally inspired by high-load Enterprise Service Bus (ESB) architectures, this solution has been completely redesigned from the ground up using modern **.NET 8** and raw SQL optimization practices.

---

## 🚀 Key Features

*   **Asynchronous Processing (Polling Pattern):** Incoming payload requests instantly return a unique `TaskId`, preventing HTTP timeouts and freeing up web server threads.
*   **Smart Rate Limiting (Throttling):** Implements dynamic per-user task limits. It intelligently counts *only active background execution slots* without blocking users from retrieving already generated data.
*   **Background Worker (Outbox Pattern):** A robust `BackgroundService` processes the execution queue sequentially, supporting **Graceful Shutdown** via `CancellationToken`.
*   **Database-First Reliability:** Pure SQL execution utilizing foreign keys, structured indexes (`IX_IncomingPackets_UserId`), and standalone tables for payloads, export results, and execution errors.
*   **SQL Injection Protection:** Complete security compliance via parameterized queries using **Dapper**.

---

## 🛠 Architecture & Tech Stack

*   **Language:** C# (.NET 8)
*   **Data Access:** Dapper (High-performance micro-ORM)
*   **Database Schema:** Relational SQL (MS SQL Server / PostgreSQL compatible)
*   **Design Principles:** SOLID, Dependency Injection (DI), Loose Coupling (Interface-driven architecture), DTO Pattern.

### System Workflow

1.  **Client** sends a raw request $\rightarrow$ `RequestProcessor` validates concurrency limits via `IRequestThrottler`.
2.  If limits are cleared $\rightarrow$ system generates a `Guid TaskId`, writes raw payload to `IncomingPackets`, and instantly responds to the Client.
3.  `DataExportWorker` (Background Daemon) polls the database every 5 seconds, processes pending tasks, and writes results to `ExportPackets` (or logs exceptions to `PacketErrors`).
4.  **Client** polls `GetResult(taskId)` $\rightarrow$ system returns current status (`Processing`, `Success`, or `Error`) and releases the concurrency lock upon data delivery.

---

## 📂 Project Structure

```text
├── src/
│   ├── BackgroundServices/
│   │   └── DataExportWorker.cs       # Async background queue processor
│   ├── Core/
│   │   └── RequestProcessor.cs       # Central orchestrator (Business logic)
│   ├── Infrastructure/
│   │   ├── DbRequestRepository.cs    # Direct DB access & Task creation
│   │   └── DbRequestThrottler.cs     # Concurrency limit verification via SQL
│   ├── Interfaces/
│   │   ├── IRequestReceiver.cs       # Contract for incoming request operations
│   │   └── IRequestThrottler.cs      # Contract for rate limiting
│   └── Database/
│       └── schema.sql                # Production-ready SQL DDL schema with indexes


---

## 💾 Database Schema Quick View
The module relies on optimized, index-driven tables to ensure microsecond-level throttling checks even under millions of queue records:

UserLimits: Stores per-user configuration for maximum concurrent background tasks.

IncomingPackets: The main queue table. Optimized with a non-clustered index IX_IncomingPackets_UserId to ensure that task counting operations avoid costly table scans.

ExportPackets: Holds the successfully generated XML payloads ready for client pickup.

PacketErrors: Dedicated error log table to ensure failed tasks free up user concurrency slots immediately.

-- Main queue tracking table example
CREATE TABLE IncomingPackets (
    TaskId VARCHAR(36) PRIMARY KEY,
    UserId VARCHAR(50) NOT NULL,
    PayloadData TEXT NOT NULL,
    CreatedAt DATETIME NOT NULL DEFAULT GETDATE()
);

CREATE INDEX IX_IncomingPackets_UserId ON IncomingPackets(UserId);

---

##  🔧 How to Run & Extend

1. Clone the repository.

2. Execute the SQL script located in src/Database/schema.sql on your database server.

3. Register the services in your .NET Dependency Injection container (Program.cs):

// Register DB Connection (Replace with your actual connection string)
builder.Services.AddTransient<IDbConnection>((sp) => new SqlConnection(connectionString));

// Register Infrastructure Layer
builder.Services.AddScoped<IRequestThrottler, DbRequestThrottler>();
builder.Services.AddScoped<DbRequestRepository>();

// Register Core Business Logic
builder.Services.AddScoped<IRequestReceiver, RequestProcessor>();

// Register Background Worker Daemon
builder.Services.AddHostedService<DataExportWorker>();