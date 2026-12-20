namespace FriendPeanut.Application.Authorization;

/// <summary>
/// Permission names (<c>resource.action</c>, API §4). Names marked from the
/// specification are normative; the <c>admin.*</c> names follow the same
/// convention for API §4's admin routes (whose permission names are not
/// spelled out) and are interim pending the OpenAPI permission freeze (O-5).
/// </summary>
public static class PermissionCatalog
{
    // Business permissions named in API §4.
    public const string StockView = "stock.view";
    public const string StockCreate = "stock.create";
    public const string StockConfirm = "stock.confirm";
    public const string StockApprove = "stock.approve";
    public const string StockPost = "stock.post";
    public const string StockReverse = "stock.reverse";
    public const string ProductionComplete = "production.complete";
    public const string AgricultureManage = "agriculture.manage";
    public const string TradeApprove = "trade.approve";
    public const string FinancePost = "finance.post";
    public const string PartnersView = "partners.view";
    public const string ReportsExport = "reports.export";
    public const string AiUse = "ai.use";

    // Support permissions named in API §6 / NETWORK_SECURITY §4.
    public const string SupportOverviewRead = "support.overview.read";
    public const string SupportDevicesView = "support.devices.view";
    public const string SupportDevicesManage = "support.devices.manage";
    public const string SupportLogsRead = "support.logs.read";
    public const string SupportNetworkRead = "support.network.read";
    public const string SupportNetworkPlan = "support.network.plan";
    public const string SupportNetworkApply = "support.network.apply";
    public const string SupportVpnRead = "support.vpn.read";
    public const string SupportVpnManage = "support.vpn.manage";
    public const string SupportServicesRestart = "support.services.restart";
    public const string SupportBackupRead = "support.backup.read";
    public const string SupportBackupRun = "support.backup.run";
    public const string SupportRestorePlan = "support.restore.plan";
    public const string SupportRestoreApply = "support.restore.apply";
    public const string SupportUpdatesPlan = "support.updates.plan";
    public const string SupportUpdatesApply = "support.updates.apply";
    public const string SupportDiagnosticsExport = "support.diagnostics.export";

    // Admin permissions (API §4 routes; names interim pending O-5 freeze).
    public const string AdminUsersManage = "admin.users.manage";
    public const string AdminRolesManage = "admin.roles.manage";
    public const string AdminGrantsManage = "admin.grants.manage";
    public const string AdminSettingsManage = "admin.settings.manage";

    /// <summary>All supported operational capabilities of a named TechnicalSupport account (NETWORK_SECURITY §4).</summary>
    public static readonly string[] TechnicalSupportPermissions =
    [
        SupportOverviewRead, SupportDevicesView, SupportDevicesManage, SupportLogsRead,
        SupportNetworkRead, SupportNetworkPlan, SupportNetworkApply, SupportVpnRead,
        SupportVpnManage, SupportServicesRestart, SupportBackupRead, SupportBackupRun,
        SupportRestorePlan, SupportRestoreApply, SupportUpdatesPlan, SupportUpdatesApply,
        SupportDiagnosticsExport,
    ];

    public static readonly string[] BusinessPermissions =
    [
        StockView, StockCreate, StockConfirm, StockApprove, StockPost, StockReverse,
        ProductionComplete, AgricultureManage, TradeApprove, FinancePost, PartnersView,
        ReportsExport, AiUse,
    ];

    public static readonly string[] AdminPermissions =
    [
        AdminUsersManage, AdminRolesManage, AdminGrantsManage, AdminSettingsManage,
    ];

    // Operations/import permissions (OPS-05/06; interim names pending O-5 freeze).
    public const string OpsImportManage = "ops.import.manage";
    public const string OpsReconciliationAccept = "ops.reconciliation.accept";

    public static readonly string[] OpsPermissions =
    [
        OpsImportManage, OpsReconciliationAccept,
    ];

    public static readonly string[] All =
        [.. BusinessPermissions, .. TechnicalSupportPermissions, .. AdminPermissions, .. OpsPermissions];

    public static bool IsKnown(string permissionName) => All.Contains(permissionName);
}
