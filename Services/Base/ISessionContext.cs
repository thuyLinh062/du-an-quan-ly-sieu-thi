using System;
using System.Collections.Generic;
using SupermarketManagementSystem.Entities;

namespace SupermarketManagementSystem
{
    // Ngữ cảnh phiên đăng nhập hiện tại (BR12)
    public interface ISessionContext
    {
        Employee? CurrentUser { get; }
        bool IsAuthenticated { get; }
        bool IsManagement { get; }
        bool CanSell { get; }
        bool CanManageInventory { get; }

        void Initialize(Employee employee);
        void Clear();
        void RequireManagement();
        void RequireSeller();
        void RequireInventoryAccess();
    }
}
