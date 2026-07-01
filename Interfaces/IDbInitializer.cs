using System;
using System.Collections.Generic;
using System.Text;

namespace AsyncRequestModule.Interfaces
{
    public interface IDbInitializer
    {
        void InitializeDatabase();
        void SeedDefaultLimits(string userId, int maxTasks);
    }
}
