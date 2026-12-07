import type { Transfer, TransferStatus } from "@/lib/types";

export const statusLabels: Record<TransferStatus, string> = {
  Requested: "Solicitada",
  Approved: "Aprovada",
  InTransit: "Em trânsito",
  Received: "Recebida",
  Rejected: "Rejeitada",
  Cancelled: "Cancelada",
};

export const statusFilters: { value: TransferStatus | "all"; label: string }[] = [
  { value: "all", label: "Todas" },
  { value: "Requested", label: "Solicitadas" },
  { value: "Approved", label: "Aprovadas" },
  { value: "InTransit", label: "Em trânsito" },
  { value: "Received", label: "Recebidas" },
  { value: "Rejected", label: "Rejeitadas" },
  { value: "Cancelled", label: "Canceladas" },
];

export type TransferAction = "approve" | "ship" | "receive" | "cancel" | "reject";

// The API decides what is valid; the screen only offers the moves that can succeed.
export function availableActions(status: TransferStatus): TransferAction[] {
  switch (status) {
    case "Requested":
      return ["approve", "reject", "cancel"];
    case "Approved":
      return ["ship", "cancel"];
    case "InTransit":
      return ["receive"];
    default:
      return [];
  }
}

export const actionMessages: Record<TransferAction, string> = {
  approve: "Transferência aprovada. As unidades estão reservadas na origem.",
  ship: "Transferência marcada como enviada.",
  receive: "Recebimento confirmado. O estoque do destino foi atualizado.",
  cancel: "Transferência cancelada.",
  reject: "Transferência rejeitada.",
};

export function countByStatus(transfers: Transfer[]) {
  const counts: Record<string, number> = { all: transfers.length };
  for (const transfer of transfers)
    counts[transfer.status] = (counts[transfer.status] ?? 0) + 1;
  return counts;
}

export function sortTransfers(transfers: Transfer[]) {
  return [...transfers].sort((a, b) => b.id - a.id);
}
