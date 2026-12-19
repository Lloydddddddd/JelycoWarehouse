
import {
  useCallback,
  useEffect,
  useState,
} from "react";

import styles from "./Dashboard.module.css";
import LoadingSpinner from "./common/LoadingSpinner";

import {
  FiPackage,
  FiArchive,
  FiDollarSign,
  FiAlertTriangle,
  FiArrowDownCircle,
  FiArrowUpCircle,
} from "react-icons/fi";

import StatCard from "./StatCard";
import Button from "./ui/Button";

import { getDashboard } from "../services/dashboardService";
import type { Dashboard as DashboardModel } from "../models/Dashboard";

import { useAuth } from "../context/AuthContext";

import {
  canManageInventory,
  canOperateWarehouse,
  canViewReports,
} from "../utils/permissions";

export default function Dashboard() {
  const { user } = useAuth();

  const [data, setData] =
    useState<DashboardModel | null>(null);

  const [loading, setLoading] = useState(true);

  const [error, setError] = useState("");

  const loadDashboard = useCallback(async () => {
    try {
      setLoading(true);
      setError("");

      const result = await getDashboard();

      setData(result);
    } catch (err) {
      console.error(err);

      setError("Unable to load dashboard data.");

      setData(null);
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    loadDashboard();
  }, [loadDashboard]);

  function formatCurrency(value: number) {
    return `₱${value.toLocaleString(undefined, {
      minimumFractionDigits: 2,
      maximumFractionDigits: 2,
    })}`;
  }

  // Feature #23: Respect existing role permissions.
  const inventoryReportLink = canViewReports(user)
    ? "/reports?type=inventory"
    : undefined;

  const lowStockReportLink = canViewReports(user)
    ? "/reports?type=lowStock"
    : undefined;

  const itemsLink = canManageInventory(user)
    ? "/items"
    : inventoryReportLink;

  const deliveriesLink = canOperateWarehouse(user)
    ? "/supplier-deliveries"
    : canViewReports(user)
      ? "/reports?type=deliveries"
      : undefined;

  const releasesLink = canOperateWarehouse(user)
    ? "/warehouse-releases"
    : canViewReports(user)
      ? "/reports?type=releases"
      : undefined;

  if (loading) {
    return (
      <LoadingSpinner text="Loading dashboard..." />
    );
  }

  if (error) {
    return (
      <div className={styles.loading}>
        <div>
          <p>{error}</p>

          <Button onClick={loadDashboard}>
            Try Again
          </Button>
        </div>
      </div>
    );
  }

  if (!data) {
    return (
      <p className={styles.loading}>
        No dashboard data available.
      </p>
    );
  }

  return (
    <div className={styles.grid}>
      <StatCard
        title="Total Items"
        value={data.totalItems}
        icon={<FiPackage />}
        to={itemsLink}
      />

      <StatCard
        title="Total Stock"
        value={data.totalStock}
        icon={<FiArchive />}
        to={inventoryReportLink}
      />

      <StatCard
        title="Inventory Value"
        value={formatCurrency(data.inventoryValue)}
        icon={<FiDollarSign />}
        to={inventoryReportLink}
      />

      <StatCard
        title="Low Stock Items"
        value={data.lowStockItems}
        icon={<FiAlertTriangle />}
        to={lowStockReportLink}
      />

      <StatCard
        title="Stock In"
        value={data.totalIn}
        icon={<FiArrowDownCircle />}
        to={deliveriesLink}
      />

      <StatCard
        title="Stock Out"
        value={data.totalOut}
        icon={<FiArrowUpCircle />}
        to={releasesLink}
      />
    </div>
  );
}
