using AsyncRequestModule.Interfaces;
using System;
using System.Collections.Generic;
using System.Data;
using System.Text;
using Dapper;

namespace AsyncRequestModule.Infrastructure
{
    // Класс подписывает контракт и берет на себя всю работу с БД
    public class DbRequestThrottler : IRequestThrottler
    {
        private readonly IDbConnection _dbConnection;

        // Через конструктор мы передаем готовое подключение к базе данных.
        // Это позволяет классу быть гибким и работать с любой СУБД.
        public DbRequestThrottler(IDbConnection dbConnection)
        {
            _dbConnection = dbConnection;
        }

        public bool CanUserProcessRequest(string userId)
        {
            // 1. Получаем лимит пользователя из таблицы UserLimits
            string limitQuery = "SELECT MaxBackgroundTasks FROM UserLimits WHERE UserId = @UserId;";
            int? maxTasks = _dbConnection.QueryFirstOrDefault<int?>(limitQuery, new { UserId = userId });

            // Если пользователя нет в настройках, по умолчанию разрешаем 1 задачу
            if (maxTasks == null)
            {
                maxTasks = 1; 
            }

            /// Считаем только те TASKID, которые сейчас РЕАЛЬНО формируются в фоне.
            // Если пакет уже сформирован (есть запись в ExportPackets) или упал с ошибкой (есть в PacketErrors),
            // значит фоновый процесс ЗАВЕРШЕН, и слот лимита освободился.
            string countQuery = @"
                SELECT COUNT(*) 
                FROM IncomingPackets ip
                WHERE ip.UserId = @UserId 
                -- Проверяем, что пакет еще НЕ сформирован (нет в ExportPackets)
                AND NOT EXISTS (
                SELECT 1 FROM ExportPackets ep WHERE ep.TaskId = ip.TaskId
                )
                -- Проверяем, что процесс НЕ завершился ошибкой (нет в PacketErrors)
                AND NOT EXISTS (
                SELECT 1 FROM PacketErrors pe WHERE pe.TaskId = ip.TaskId
                );";

            int currentActiveTasks = _dbConnection.ExecuteScalar<int>(countQuery, new { UserId = userId });

            // 3. Проверяем: если текущих задач меньше лимита — возвращаем true 
            return currentActiveTasks < maxTasks;
        }
    }
}
