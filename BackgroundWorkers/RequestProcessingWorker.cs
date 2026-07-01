using Dapper;
using Microsoft.Extensions.Hosting;
using System;
using System.Collections.Generic;
using System.Data;
using System.Text;

namespace AsyncRequestModule.BackgroundWorkers
{
    // Наследуемся от встроенного в .NET BackgroundService.
    // Этот класс будет автоматически запущен платформой в фоновом потоке.
    public class RequestProcessingWorker : BackgroundService
    {
        private readonly IDbConnection _dbConnection;
        private readonly TimeSpan _pollInterval = TimeSpan.FromSeconds(5); // Опрос каждые 5 секунд

        public RequestProcessingWorker(IDbConnection dbConnection)
        {
            _dbConnection = dbConnection;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            // Этот цикл крутится в фоне, пока работает все приложение
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await ProcessNextTaskAsync();
                }
                catch (Exception ex)
                {
                    // В реальном проекте здесь должен быть логгер (ILogger)
                    Console.WriteLine($"Worker error: {ex.Message}");
                }

                // Засыпаем на 5 секунд перед следующей проверкой базы
                await Task.Delay(_pollInterval, stoppingToken);
            }
        }

        private async Task ProcessNextTaskAsync()
        {
            // 1. Ищем один входящий пакет, который еще НЕ был обработан 
            // (его нет ни в ExportPackets, ни в PacketErrors)
            string findTaskSql = @"
                SELECT TOP 1 ip.TaskId, ip.UserId, ip.PayloadData 
                FROM IncomingPackets ip
                WHERE NOT EXISTS (SELECT 1 FROM ExportPackets ep WHERE ep.TaskId = ip.TaskId)
                  AND NOT EXISTS (SELECT 1 FROM PacketErrors pe WHERE pe.TaskId = ip.TaskId)
                ORDER BY ip.CreatedAt ASC;";

            var task = await _dbConnection.QueryFirstOrDefaultAsync<dynamic>(findTaskSql);

            // Если новых задач в очереди нет — просто выходим
            if (task == null) return;

            string taskId = task.TaskId;
            string userId = task.UserId;
            string payload = task.PayloadData;

            try
            {
                // Шаг 3 Имитация тяжелого процесса сбора данных и формирования пакетов
                string generatedXmlResult = await AssembleDataAsync(payload);

                // Шаг 5 Запись сформированного пакета в ExportPackets
                string insertExportSql = @"
                    INSERT INTO ExportPackets (TaskId, UserId, PacketNumber, ContentData, IsSent, ProcessedAt)
                    VALUES (@TaskId, @UserId, @PacketNumber, @ContentData, 0, @ProcessedAt);"; 

                await _dbConnection.ExecuteAsync(insertExportSql, new
                {
                    TaskId = taskId,
                    UserId = userId,
                    PacketNumber = 1, // Для простоты — первый пакет
                    ContentData = generatedXmlResult,
                    ProcessedAt = DateTime.UtcNow
                });
            }
            catch (Exception ex)
            {
                // Шаг 4 Если произошла ошибка формирования — пишем в PacketErrors
                string insertErrorSql = @"
                    INSERT INTO PacketErrors (TaskId, SequenceNumber, ErrorMessage, ErrorCode)
                    VALUES (@TaskId, @SequenceNumber, @ErrorMessage, @ErrorCode);";

                await _dbConnection.ExecuteAsync(insertErrorSql, new
                {
                    TaskId = taskId,
                    SequenceNumber = 1,
                    ErrorMessage = ex.Message,
                    ErrorCode = "ERR01"
                });
            }
        }

        // Имитация тяжелой бизнес-логики (сбор данных)
        private async Task<string> AssembleDataAsync(string payload)
        {
            // Имитируем тяжелую работу базы/сервера в течение 3 секунд
            await Task.Delay(3000);

            // Если во входящем xml есть слово "error" — искусственно вызовем сбой для проверки Шага 4
            if (payload.Contains("error", StringComparison.OrdinalIgnoreCase))
            {
                throw new Exception("Business logic error: Failed to aggregate data from external subsystem."); 
            }

            // Возвращаем готовый результат (Шаг 5)
            return $"<Response><Status>Success</Status><Data>Aggregated result for {payload}</Data></Response>";
        }
    }
}
