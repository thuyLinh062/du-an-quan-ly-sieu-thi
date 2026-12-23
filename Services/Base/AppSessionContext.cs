namespace SupermarketManagementSystem
{
    public class AppSessionContext : ISessionContext
    {
        public Employee? CurrentUser { get; private set; }
        public Employee? CurrentEmployee => CurrentUser;
        public bool IsAuthenticated => CurrentUser != null;
        public bool IsManagement => CurrentUser?.Role == EmployeeRole.Manager;
        public bool CanSell => CurrentUser?.Role == EmployeeRole.Manager || CurrentUser?.Role == EmployeeRole.Cashier;
        public bool CanManageInventory => CurrentUser?.Role == EmployeeRole.Manager || CurrentUser?.Role == EmployeeRole.WarehouseStaff;

        public void Initialize(Employee employee)
        {
            CurrentUser = employee ?? throw new ArgumentNullException(nameof(employee));
        }

        public void Clear()
        {
            CurrentUser = null;
        }

        public void RequireManagement()
        {
            if (!IsManagement)
                throw new PermissionDeniedException("Chỉ Quản lý mới có quyền thực hiện thao tác này.");
        }

        public void RequireSeller()
        {
            if (!CanSell)
                throw new PermissionDeniedException("Bạn không có quyền bán hàng.");
        }

        public void RequireInventoryAccess()
        {
            if (!CanManageInventory)
                throw new PermissionDeniedException("Bạn không có quyền truy cập nghiệp vụ kho.");
        }
    }
}