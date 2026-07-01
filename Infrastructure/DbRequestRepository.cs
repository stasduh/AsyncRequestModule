using AsyncRequestModule.Interfaces;
using Dapper;
using System;
using System.Collections.Generic;
using System.Data;
using System.Text;

namespace AsyncRequestModule.Infrastructure
{
    public class DbRequestRepository
    {
        private readonly IDbConnection _dbConnection;

        public DbRequestRepository(IDbConnection dbConnection)
        {
            _dbConnection = dbConnection;
        }

        // Метод сохраняет входящий сырой пакет и возвращает сгенерированный TASKID
        public string SaveIncomingPacket(string userId, string rawXml)
        {
            // Генерируем уникальный TASKID (Guid)
            string taskId = Guid.NewGuid().ToString();

            // SQL-запрос для вставки записи в таблицу ВходящиеПакеты
            string sql = @"
                INSERT INTO IncomingPackets (TaskId, UserId, PayloadData, CreatedAt)
                VALUES (@TaskId, @UserId, @PayloadData, @CreatedAt);";

            // Выполняем параметризованный запрос через Dapper
            _dbConnection.Execute(sql, new
            {
                TaskId = taskId,
                UserId = userId,
                PayloadData = rawXml, // Храним как текст 
                CreatedAt = DateTime.UtcNow // Записываем время в формате UTC (стандарт для веб-сервисов)
            });

            return taskId;
        }
        public ExportResult GetPacketStatusAndData(string taskId)
        {
            // 1. Проверяем, есть ли готовый пакет в ExportPackets
            string exportQuery = "SELECT ContentData FROM ExportPackets WHERE TaskId = @TaskId;";
            string contentData = _dbConnection.QueryFirstOrDefault<string>(exportQuery, new { TaskId = taskId });

            if (contentData != null)
            {
                // Пакет готов! Помечаем, что он отправлен клиенту (IsSent = 1)
                string updateSql = "UPDATE ExportPackets SET IsSent = 1, ProcessedAt = @Now WHERE TaskId = @TaskId;";
                _dbConnection.Execute(updateSql, new { TaskId = taskId, Now = DateTime.UtcNow });

                return new ExportResult { Status = "Success", ContentData = contentData };
            }

            // 2. Если пакета нет, проверяем, может процесс завершился ошибкой
            string errorQuery = "SELECT ErrorMessage FROM PacketErrors WHERE TaskId = @TaskId;";
            string errorMessage = _dbConnection.QueryFirstOrDefault<string>(errorQuery, new { TaskId = taskId });

            if (errorMessage != null)
            {
                return new ExportResult { Status = "Error", ErrorMessage = errorMessage };
            }

            // 3. Если нет ни в готовых, ни в ошибках — значит, воркер еще крутит задачу в фоне
            return new ExportResult { Status = "Processing" };
        }
    }

}
