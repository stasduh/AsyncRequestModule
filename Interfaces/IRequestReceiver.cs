using System;
using System.Collections.Generic;
using System.Text;

namespace AsyncRequestModule.Interfaces
{
    public interface IRequestReceiver
    {
        // Прием пакета
        string ProcessIncomingRequest(string userId, string rawXml);

        // Получение результата по TASKID
        ExportResult GetResult(string taskId);
    }

    // Вспомогательный класс для красивого ответа (DTO - Data Transfer Object)
    public class ExportResult
    {
        public string Status { get; set; }        // Processing, Success, Error
        public string ContentData { get; set; }   // Сам XML (если готов)
        public string ErrorMessage { get; set; }  // Текст ошибки (если упал)
    }
}
