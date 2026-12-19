
import { useEffect, useState } from "react";

import PageHeader from "../components/PageHeader";
import DataTable from "../components/common/DataTable";
import SearchBar from "../components/common/SearchBar";

import { getTransactions } from "../services/transactionService";

import type { Transaction } from "../models/Transaction";

import styles from "./TransactionsPage.module.css";

export default function TransactionsPage() {
  const [transactions, setTransactions] =
    useState<Transaction[]>([]);

  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [search, setSearch] = useState("");

  const [type, setType] = useState("All");
  const [startDate, setStartDate] = useState("");
  const [endDate, setEndDate] = useState("");

  const invalidDateRange = Boolean(
    startDate && endDate && startDate > endDate
  );

  useEffect(() => {
    if (invalidDateRange) {
      setLoading(false);
      return;
    }

    const controller = new AbortController();

    async function loadTransactions() {
      setLoading(true);
      setError("");

      try {
        const result = await getTransactions(
          {
            type,
            startDate,
            endDate,
          },
          controller.signal
        );

        if (!controller.signal.aborted) {
          setTransactions(result);
        }
      } catch (error) {
        if (!controller.signal.aborted) {
          setError(
            error instanceof Error
              ? error.message
              : "Failed to load transactions."
          );
        }
      } finally {
        if (!controller.signal.aborted) {
          setLoading(false);
        }
      }
    }

    void loadTransactions();

    return () => controller.abort();
  }, [type, startDate, endDate, invalidDateRange]);

  const filteredTransactions = transactions.filter(
    (transaction) => {
      const searchText = search.trim().toLowerCase();

      return [
        transaction.itemName,
        transaction.type,
        transaction.recordedBy,
        transaction.reference,
      ].some((value) =>
        (value ?? "").toLowerCase().includes(searchText)
      );
    }
  );

  function clearFilters() {
    setSearch("");
    setType("All");
    setStartDate("");
    setEndDate("");
  }

  return (
    <>
      <PageHeader
        title="Transactions"
        subtitle="View warehouse stock movements"
      />

      <div className={styles.filters}>
        <div className={styles.search}>
          <SearchBar
            value={search}
            onChange={setSearch}
            placeholder="Search transactions..."
          />
        </div>

        <div className={styles.field}>
          <label htmlFor="transaction-type">
            Transaction type
          </label>

          <select
            id="transaction-type"
            value={type}
            onChange={(e) => setType(e.target.value)}
          >
            <option value="All">All transactions</option>
            <option value="IN">IN</option>
            <option value="OUT">OUT</option>
          </select>
        </div>

        <div className={styles.field}>
          <label htmlFor="start-date">Start date</label>

          <input
            id="start-date"
            type="date"
            value={startDate}
            onChange={(e) => setStartDate(e.target.value)}
          />
        </div>

        <div className={styles.field}>
          <label htmlFor="end-date">End date</label>

          <input
            id="end-date"
            type="date"
            value={endDate}
            onChange={(e) => setEndDate(e.target.value)}
          />
        </div>

        <button
          type="button"
          className={styles.clearButton}
          onClick={clearFilters}
        >
          Clear filters
        </button>
      </div>

      {invalidDateRange ? (
        <p role="alert" className={styles.error}>
          Start date cannot be after end date.
        </p>
      ) : error ? (
        <p role="alert" className={styles.error}>
          {error}
        </p>
      ) : loading ? (
        <p>Loading transactions...</p>
      ) : (
        <>
          <p className={styles.resultCount}>
            Showing {filteredTransactions.length} transactions
          </p>

          {filteredTransactions.length === 0 ? (
            <p className={styles.empty}>
              No matching transactions found.
            </p>
          ) : (
            <div className={styles.tableWrapper}>
              <DataTable
                columns={[
                  {
                    header: "Item",
                    accessor: "itemName",
                    sortable: true,
                  },
                  {
                    header: "Type",
                    accessor: "type",
                    sortable: true,
                    render: (transaction) => (
                      <span
                        className={
                          transaction.type === "IN"
                            ? styles.inType
                            : styles.outType
                        }
                      >
                        {transaction.type}
                      </span>
                    ),
                  },
                  {
                    header: "Quantity",
                    accessor: "quantity",
                    sortable: true,
                  },
                  {
                    header: "Date",
                    accessor: "date",
                    sortable: true,
                    render: (transaction) => {
                      const [year, month, day] = transaction.date
                        .slice(0, 10)
                        .split("-")
                        .map(Number);

                      return new Date(
                        year,
                        month - 1,
                        day
                      ).toLocaleDateString("en-PH", {
                        year: "numeric",
                        month: "short",
                        day: "numeric",
                      });
                    },
                  },
                  {
                    header: "Recorded by",
                    accessor: "recordedBy",
                    sortable: true,
                    render: (transaction) =>
                      transaction.recordedBy ||
                      "Not recorded",
                  },
                  {
                    header: "Reference",
                    accessor: "reference",
                    sortable: true,
                    render: (transaction) =>
                      transaction.reference || "-",
                  },
                ]}
                data={filteredTransactions}
                rowKey={(transaction) => transaction.id}
              />
            </div>
          )}
        </>
      )}
    </>
  );
}
