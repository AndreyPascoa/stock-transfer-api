"use client";

import Link from "next/link";
import { usePathname, useRouter, useSearchParams } from "next/navigation";
import { useState } from "react";
import { EmptyState, Failure, Loading, Success } from "@/components/feedback";
import { Icon } from "@/components/icon";
import { StatusBadge } from "@/components/status-badge";
import type { Product, Transfer } from "@/lib/types";
import { useResource } from "@/lib/use-resource";
import { countByStatus, sortTransfers, statusFilters } from "../model";
import { TransferDetail } from "./transfer-detail";

export function TransferWorkspace() {
  const params = useSearchParams();
  const router = useRouter();
  const pathname = usePathname();
  const transfers = useResource<Transfer[]>("/transfers");
  const products = useResource<Product[]>("/products");
  const [message, setMessage] = useState(
    params.get("criada") ? "Transferência solicitada. Agora ela aguarda aprovação." : "",
  );

  const filter = params.get("situacao") ?? "all";
  const selectedId = Number(params.get("id")) || null;
  const all = sortTransfers(transfers.data ?? []);
  const counts = countByStatus(all);
  const visible = all.filter((item) => filter === "all" || item.status === filter);
  const selected = all.find((item) => item.id === selectedId) ?? visible[0] ?? null;
  const productName = (id: number) =>
    products.data?.find((product) => product.id === id)?.name ?? "";

  // Filter and selection live in the URL, so a link or a reload opens the same view.
  function update(changes: Record<string, string | null>) {
    const next = new URLSearchParams(params);
    next.delete("criada");
    for (const [key, value] of Object.entries(changes)) {
      if (value === null) next.delete(key);
      else next.set(key, value);
    }
    router.replace(`${pathname}?${next}`, { scroll: false });
  }

  return (
    <div className="page">
      <header className="page-header">
        <div>
          <h1>Transferências</h1>
          <p className="lead">Acompanhe cada pedido da solicitação até o recebimento.</p>
        </div>
        <Link href="/transferencias/nova" className="primary-button">
          <Icon name="plus" />
          Nova transferência
        </Link>
      </header>

      {message && <Success message={message} onClose={() => setMessage("")} />}

      <div className="chip-group" role="group" aria-label="Filtrar por situação">
        {statusFilters.map((option) => (
          <button
            key={option.value}
            type="button"
            className="filter-chip"
            aria-pressed={filter === option.value}
            onClick={() =>
              update({ situacao: option.value === "all" ? null : option.value, id: null })
            }
          >
            {option.label} <span className="chip-count">{counts[option.value] ?? 0}</span>
          </button>
        ))}
      </div>

      {transfers.error && (
        <Failure message={transfers.error.message} retry={transfers.refresh} />
      )}

      {transfers.loading && !transfers.data ? (
        <Loading label="Carregando transferências…" />
      ) : visible.length === 0 ? (
        <EmptyState
          title="Nenhuma transferência nesta situação"
          text="Escolha outro filtro ou solicite uma nova transferência."
        />
      ) : (
        <div className="split">
          <section aria-label="Lista de transferências" className="panel table-panel">
            <table className="data-table">
              <thead>
                <tr>
                  <th scope="col">Nº</th>
                  <th scope="col">Produto</th>
                  <th scope="col">Origem → Destino</th>
                  <th scope="col" className="numeric">
                    Qtd.
                  </th>
                  <th scope="col">Situação</th>
                </tr>
              </thead>
              <tbody>
                {visible.map((transfer) => {
                  const active = transfer.id === selected?.id;
                  return (
                    <tr key={transfer.id} className={active ? "selected" : undefined}>
                      <td className="muted">#{transfer.id}</td>
                      <td>
                        <button
                          type="button"
                          className="row-button"
                          aria-pressed={active}
                          aria-label={`Ver transferência ${transfer.id}`}
                          onClick={() => update({ id: String(transfer.id) })}
                        >
                          <strong>{transfer.sku}</strong>
                          <span className="muted">{productName(transfer.productId)}</span>
                        </button>
                      </td>
                      <td>
                        {transfer.originStore} → {transfer.destinationStore}
                      </td>
                      <td className="numeric">
                        <strong>{transfer.quantity}</strong>
                      </td>
                      <td>
                        <StatusBadge status={transfer.status} />
                      </td>
                    </tr>
                  );
                })}
              </tbody>
            </table>
          </section>
          {selected && (
            <TransferDetail
              key={`${selected.id}-${selected.status}`}
              transfer={selected}
              onChanged={(text) => {
                setMessage(text);
                update({ id: String(selected.id) });
                transfers.refresh();
                window.dispatchEvent(new Event("transfers-changed"));
              }}
            />
          )}
        </div>
      )}
    </div>
  );
}
