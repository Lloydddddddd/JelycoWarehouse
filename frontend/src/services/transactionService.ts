
import { API } from "../config/api";
import { apiClient } from "../lib/apiClient";

import type { Transaction } from "../models/Transaction";

export interface TransactionFilters {
  type?: string;
  startDate?: string;
  endDate?: string;
}

export async function getTransactions(
  filters: TransactionFilters = {},
  signal?: AbortSignal
): Promise<Transaction[]> {
  const params = new URLSearchParams();

  if (filters.type && filters.type !== "All") {
    params.set("type", filters.type);
  }

  if (filters.startDate) {
    params.set("startDate", filters.startDate);
  }

  if (filters.endDate) {
    params.set("endDate", filters.endDate);
  }

  const query = params.toString();

  const url = query
    ? `${API.transactions.filter}?${query}`
    : API.transactions.all;

  const response = await apiClient(url, { signal });

  return response.json();
}
