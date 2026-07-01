using System;
using System.Collections.Generic;
using System.Text;

namespace AsyncRequestModule.Interfaces
{
    // Этот контракт определяет метод для проверки лимитов пользователя
    public interface IRequestThrottler
    {
        // Метод возвращает true, если запрос допустим, и false, если лимит превышен
        bool CanUserProcessRequest(string userId);
    }
}
