
import { useEffect, useMemo, useState } from "react";

import { exportToCsv } from "../utils/reportUtils";
import { printReport } from "../utils/printReport";

import PageHeader from "../components/PageHeader";
import SearchBar from "../components/common/SearchBar";
import DataTable from "../components/common/DataTable";
import Button from "../components/ui/Button";
import ReportCard from "../components/reports/ReportCard";
import { useSearchParams } from "react-router-dom";

import {
  FiPrinter,
  FiDownload,
} from "react-icons/fi";

import {
  reportConfigs,
  type ReportType,
} from "../config/reportConfigs";

import styles from "./ReportsPage.module.css";

// Reports that support date-range filtering.
const reportDateFields: Partial<Record<ReportType, string>> = {
  transactions: "date",
  deliveries: "deliveryDate",
  releases: "releaseDate",
};

export default function ReportsPage() {
  const [searchParams, setSearchParams] =
  useSearchParams();

  const requestedReport = searchParams.get("type");

  const selectedReport: ReportType =
    requestedReport &&
    Object.prototype.hasOwnProperty.call(
      reportConfigs,
      requestedReport
    )
      ? (requestedReport as ReportType)
      : "inventory";

  const [rows, setRows] = useState<any[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [search, setSearch] = useState("");

  // Date range filters.
  const [fromDate, setFromDate] = useState("");
  const [toDate, setToDate] = useState("");

  const config = reportConfigs[selectedReport];

  const dateField = reportDateFields[selectedReport];

  const supportsDateFilter = Boolean(dateField);

  const invalidDateRange = Boolean(
    supportsDateFilter &&
    fromDate &&
    toDate &&
    fromDate > toDate
  );

  useEffect(() => {
    let cancelled = false;

    async function load() {
      setLoading(true);
      setRows([]);
      setSearch("");
      setFromDate("");
      setToDate("");
      setError("");

      try {
        const data = await config.loader();

        if (!cancelled) {
          setRows(data);
        }
      } catch (error) {
        if (!cancelled) {
          console.error(error);
          setRows([]);
          setError("Failed to load report.");
        }
      } finally {
        if (!cancelled) {
          setLoading(false);
        }
      }
    }

    void load();

    return () => {
      cancelled = true;
    };
  }, [config]);

  const filteredRows = useMemo(() => {
    if (invalidDateRange) {
      return [];
    }

    const searchText = search.trim().toLowerCase();

    return rows.filter((row) => {
      // Existing search functionality.
      const matchesSearch =
        !searchText ||
        JSON.stringify(row)
          .toLowerCase()
          .includes(searchText);

      if (!matchesSearch) {
        return false;
      }

      // Leave other report types unaffected.
      if (!dateField || (!fromDate && !toDate)) {
        return true;
      }

      const rawDate = row[dateField];

      if (typeof rawDate !== "string") {
        return false;
      }

      // Preserve the calendar date returned by the API.
      const rowDate = rawDate.slice(0, 10);

      if (!/^\d{4}-\d{2}-\d{2}$/.test(rowDate)) {
        return false;
      }

      // Inclusive date range.
      if (fromDate && rowDate < fromDate) {
        return false;
      }

      if (toDate && rowDate > toDate) {
        return false;
      }

      return true;
    });
  }, [
    rows,
    search,
    dateField,
    fromDate,
    toDate,
    invalidDateRange,
  ]);

  function handleReportChange(report: ReportType) {
    if (report === selectedReport) {
      return;
    }

    setRows([]);
    setLoading(true);
    setSearch("");
    setFromDate("");
    setToDate("");
    setError("");

    setSearchParams({ type: report });
  }

  function clearFilters() {
    setSearch("");
    setFromDate("");
    setToDate("");
  }

  const actionsDisabled =
    loading ||
    Boolean(error) ||
    invalidDateRange ||
    filteredRows.length === 0;

  function handleExport() {
    if (actionsDisabled) return;

    const today = new Date()
      .toISOString()
      .split("T")[0];

    const range =
      supportsDateFilter && (fromDate || toDate)
        ? `_${fromDate || "all"}_to_${toDate || "all"}`
        : "";

    exportToCsv(
      `${config.title.replace(/\s+/g, "_")}${range}_${today}.csv`,
      filteredRows,
      config.columns
    );
  }

  function handlePrint() {
    if (actionsDisabled) return;

    const range =
      supportsDateFilter && (fromDate || toDate)
        ? ` (${fromDate || "Beginning"} to ${toDate || "Latest"})`
        : "";

    printReport(
      `${config.title}${range}`,
      filteredRows,
      config.columns
    );
  }

  return (
    <div className={styles.page}>
      <PageHeader
        title="Reports"
        subtitle="Generate and export warehouse reports"
      />

      <div className={styles.reportGrid}>
        {(Object.entries(reportConfigs) as [
          ReportType,
          typeof config
        ][]).map(([key, report]) => {
          const Icon = report.icon;

          return (
            <ReportCard
              key={key}
              title={report.title}
              description={report.description}
              icon={<Icon />}
              active={selectedReport === key}
              onClick={() => handleReportChange(key)}
            />
          );
        })}
      </div>

      <div className={styles.toolbar}>
        <SearchBar
          value={search}
          onChange={setSearch}
          placeholder="Search report..."
        />

        {supportsDateFilter && (
          <div className={styles.dateFilters}>
            <div className={styles.dateField}>
              <label htmlFor="report-from-date">
                From date
              </label>

              <input
                id="report-from-date"
                type="date"
                value={fromDate}
                onChange={(e) =>
                  setFromDate(e.target.value)
                }
              />
            </div>

            <div className={styles.dateField}>
              <label htmlFor="report-to-date">
                To date
              </label>

              <input
                id="report-to-date"
                type="date"
                value={toDate}
                onChange={(e) =>
                  setToDate(e.target.value)
                }
              />
            </div>

            <Button
              variant="secondary"
              onClick={clearFilters}
            >
              Clear filters
            </Button>
          </div>
        )}

        <div className={styles.actions}>
          <Button
            onClick={handlePrint}
            disabled={actionsDisabled}
          >
            <FiPrinter style={{ marginRight: 8 }} />
            Print
          </Button>

          <Button
            onClick={handleExport}
            disabled={actionsDisabled}
          >
            <FiDownload style={{ marginRight: 8 }} />
            Export CSV
          </Button>
        </div>
      </div>

      {invalidDateRange ? (
        <p role="alert" className={styles.error}>
          From date cannot be after To date.
        </p>
      ) : error ? (
        <p role="alert" className={styles.error}>
          {error}
        </p>
      ) : loading ? (
        <p>Loading reports...</p>
      ) : (
        <>
          <p className={styles.resultCount}>
            Showing {filteredRows.length} of{" "}
            {rows.length} records
          </p>

          {filteredRows.length === 0 ? (
            <div className={styles.placeholder}>
              <h3>No matching records</h3>
              <p>
                Try adjusting your search or date range.
              </p>
            </div>
          ) : (
            <div className={styles.tableWrapper}>
              <DataTable
                key={selectedReport}
                rowKey={config.rowKey}
                data={filteredRows}
                columns={config.columns}
              />
            </div>
          )}
        </>
      )}
    </div>
  );
}
