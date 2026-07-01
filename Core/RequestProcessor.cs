using AsyncRequestModule.Infrastructure;
using AsyncRequestModule.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace AsyncRequestModule.Core
{
    public class RequestProcessor : IRequestReceiver
    {
        private readonly IRequestThrottler _throttler;
        private readonly DbRequestRepository _repository;

        // Через конструктор мы внедряем зависимости. 
        // Процессор не знает, КАК работает база данных, он просто управляет процессом.
        public RequestProcessor(IRequestThrottler throttler, DbRequestRepository repository)
        {
            _throttler = throttler;
            _repository = repository;
        }

        public string ProcessIncomingRequest(string userId, string rawXml)
        {
            // Шаг 1 Проверка количества запущенных фоновых заданий
            if (!_throttler.CanUserProcessRequest(userId))
            {
                // Если лимит превышен — выбрасываем исключение (Возврат ошибки пользователю)
                throw new InvalidOperationException($"Rate limit exceeded for user '{userId}'. Too many active background generation tasks.");
            }

            // Шаг 2 Записывается входящий пакет в БД и генерируется TASKID
            // Метод внутри репозитория сам создаст Guid и сделает INSERT
            string taskId = _repository.SaveIncomingPacket(userId, rawXml);

            // Возврат TASKID клиенту (система ответила быстро, поток не заблокирован)
            return taskId;
        }
        public ExportResult GetResult(string taskId)
        {
            if (string.IsNullOrWhiteSpace(taskId))
            {
                throw new ArgumentException("TaskId cannot be empty.", nameof(taskId));
            }

            // Просто перенаправляем запрос в репозиторий баз данных
            return _repository.GetPacketStatusAndData(taskId);
        }
    }
}
