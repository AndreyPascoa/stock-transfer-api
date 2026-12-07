"use client";

import { useState } from "react";
import { Failure } from "@/components/feedback";
import { StatusBadge } from "@/components/status-badge";
import { ApiError, request } from "@/lib/api-client";
import { formatDateTime, formatUnits } from "@/lib/format";
import type { ProductStock, Transfer } from "@/lib/types";
import { useResource } from "@/lib/use-resource";
import { actionMessages, availableActions, statusLabels, type TransferAction } from "../model";

export function TransferDetail({
  transfer,
  onChanged,
}: {
  transfer: Transfer;
  onChanged: (message: string) => void;
}) {
  const actions = availableActions(transfer.status);
  const [busy, setBusy] = useState<TransferAction | null>(null);
  const [error, setError] = useState("");
  const [rejecting, setRejecting] = useState(false);
  const [reason, setReason] = useState("");
  const stock = useResource<ProductStock[]>(
    transfer.status === "Requested" ? `/products/${transfer.productId}/stock` : null,
  );
  const origin = stock.data?.find((item) => item.storeId === transfer.originStoreId);

  async function run(action: TransferAction) {
    if (action === "reject" && !reason.trim()) {
      setError("Informe o motivo da rejeição.");
      return;
    }
    setBusy(action);
    setError("");
    try {
      await request(`/transfers/${transfer.id}/${action}`, {
        method: "POST",
        body: action === "reject" ? { reason: reason.trim() } : undefined,
      });
      onChanged(actionMessages[action]);
    } catch (failure) {
      setError(
        failure instanceof ApiError
          ? failure.message
          : "Não foi possível concluir a ação. Tente novamente.",
      );
      setBusy(null);
    }
  }

  return (
    <aside className="panel detail" aria-labelledby="detalhe-titulo">
      <div className="detail-header">
        <div>
          <span className="muted">Transferência #{transfer.id}</span>
          <h2 id="detalhe-titulo">
            {formatUnits(transfer.quantity)} · {transfer.sku}
          </h2>
        </div>
        <StatusBadge status={transfer.status} />
      </div>

      <dl className="route">
        <div>
          <dt>Origem</dt>
          <dd>{transfer.originStore}</dd>
        </div>
        <div>
          <dt>Destino</dt>
          <dd>{transfer.destinationStore}</dd>
        </div>
      </dl>

      <div>
        <h3 className="section-title">Histórico</h3>
        <ol className="timeline">
          {transfer.history.map((event, index) => (
            <li key={index} className={`timeline-item status-${event.status}`}>
              <span className="timeline-dot" aria-hidden="true" />
              <div>
                <strong>{statusLabels[event.status]}</strong>
                <span className="muted">
                  <time dateTime={event.occurredAt}>{formatDateTime(event.occurredAt)}</time>
                </span>
                {event.note && <q className="timeline-note">{event.note}</q>}
              </div>
            </li>
          ))}
        </ol>
      </div>

      {error && <Failure message={error} />}

      {actions.length === 0 ? (
        <p className="closed-note">Transferência encerrada. Nenhuma ação disponível.</p>
      ) : rejecting ? (
        <div className="action-stack">
          <label className="field">
            Motivo da rejeição
            <textarea
              rows={3}
              maxLength={500}
              value={reason}
              autoFocus
              onChange={(event) => setReason(event.target.value)}
              placeholder="Ex.: estoque reservado para uma obra"
            />
          </label>
          <div className="button-row">
            <button
              type="button"
              className="danger-button"
              disabled={busy !== null}
              onClick={() => run("reject")}
            >
              {busy === "reject" ? "Rejeitando…" : "Confirmar rejeição"}
            </button>
            <button
              type="button"
              className="secondary-button"
              disabled={busy !== null}
              onClick={() => {
                setRejecting(false);
                setError("");
              }}
            >
              Voltar
            </button>
          </div>
        </div>
      ) : (
        <div className="action-stack">
          {actions.includes("approve") && (
            <button
              type="button"
              className="primary-button"
              disabled={busy !== null}
              onClick={() => run("approve")}
            >
              {busy === "approve" ? "Aprovando…" : `Aprovar e reservar ${formatUnits(transfer.quantity)}`}
            </button>
          )}
          {actions.includes("ship") && (
            <button
              type="button"
              className="primary-button"
              disabled={busy !== null}
              onClick={() => run("ship")}
            >
              {busy === "ship" ? "Registrando…" : "Marcar como enviada"}
            </button>
          )}
          {actions.includes("receive") && (
            <button
              type="button"
              className="primary-button"
              disabled={busy !== null}
              onClick={() => run("receive")}
            >
              {busy === "receive" ? "Registrando…" : "Confirmar recebimento"}
            </button>
          )}
          <div className="button-row">
            {actions.includes("reject") && (
              <button
                type="button"
                className="secondary-button tone-danger"
                disabled={busy !== null}
                onClick={() => setRejecting(true)}
              >
                Rejeitar…
              </button>
            )}
            {actions.includes("cancel") && (
              <button
                type="button"
                className="secondary-button"
                disabled={busy !== null}
                onClick={() => run("cancel")}
              >
                {busy === "cancel"
                  ? "Cancelando…"
                  : transfer.status === "Approved"
                    ? "Cancelar e liberar reserva"
                    : "Cancelar"}
              </button>
            )}
          </div>
          {origin && (
            <p className="field-hint">
              {origin.store} tem {formatUnits(origin.available)} disponíveis. Depois de
              aprovar, ficam {formatUnits(origin.available - transfer.quantity)}
              {origin.available - transfer.quantity < origin.minimumQuantity &&
                `, abaixo do mínimo de ${origin.minimumQuantity}`}
              .
            </p>
          )}
        </div>
      )}
    </aside>
  );
}
