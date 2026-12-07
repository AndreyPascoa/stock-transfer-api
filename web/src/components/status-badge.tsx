import type { TransferStatus } from "@/lib/types";
import { statusLabels } from "@/features/transfers/model";

// Colour, dot and text together, so the status never depends on colour alone.
export function StatusBadge({ status }: { status: TransferStatus }) {
  return (
    <span className={`badge status-${status}`}>
      <span className="badge-dot" aria-hidden="true" />
      {statusLabels[status]}
    </span>
  );
}
