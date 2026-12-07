import { daysSince, normalize } from "@/lib/format";
import type { Suggestion, Transfer } from "@/lib/types";

export type Summary = {
  storesBelowMinimum: number;
  productsBelowMinimum: number;
  waitingApproval: number;
  oldestWaitingDays: number | null;
  inTransit: number;
  unitsInTransit: number;
  toBuy: number;
};

export function summarize(
  suggestions: Suggestion[],
  transfers: Transfer[],
  now = Date.now(),
): Summary {
  const waiting = transfers.filter((transfer) => transfer.status === "Requested");
  const moving = transfers.filter((transfer) => transfer.status === "InTransit");
  return {
    storesBelowMinimum: new Set(suggestions.map((item) => item.storeId)).size,
    productsBelowMinimum: new Set(suggestions.map((item) => item.productId)).size,
    waitingApproval: waiting.length,
    oldestWaitingDays: waiting.length
      ? Math.max(...waiting.map((transfer) => daysSince(transfer.requestedAt, now)))
      : null,
    inTransit: moving.length,
    unitsInTransit: moving.reduce((sum, transfer) => sum + transfer.quantity, 0),
    toBuy: suggestions.reduce((sum, item) => sum + item.uncovered, 0),
  };
}

export function filterSuggestions(
  suggestions: Suggestion[],
  search: string,
  storeId: string,
) {
  const term = normalize(search.trim());
  return suggestions.filter(
    (item) =>
      (storeId === "" || String(item.storeId) === storeId) &&
      normalize(`${item.sku} ${item.product} ${item.store}`).includes(term),
  );
}

export function newTransferLink(
  suggestion: Suggestion,
  originStoreId: number,
  quantity: number,
) {
  const query = new URLSearchParams({
    produto: String(suggestion.productId),
    destino: String(suggestion.storeId),
    origem: String(originStoreId),
    quantidade: String(quantity),
  });
  return `/transferencias/nova?${query}`;
}

export function waitingText(days: number | null) {
  if (days === null) return "nenhum pedido parado";
  if (days === 0) return "todas de hoje";
  return `a mais antiga há ${days} ${days === 1 ? "dia" : "dias"}`;
}
