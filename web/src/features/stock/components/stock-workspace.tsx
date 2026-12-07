"use client";

import Link from "next/link";
import { usePathname, useRouter, useSearchParams } from "next/navigation";
import { useState } from "react";
import { EmptyState, Failure, Loading, Success } from "@/components/feedback";
import { Icon } from "@/components/icon";
import type { StockItem, Store } from "@/lib/types";
import { useResource } from "@/lib/use-resource";
import { StockRow } from "./stock-row";

export function StockWorkspace() {
  const params = useSearchParams();
  const router = useRouter();
  const pathname = usePathname();
  const stores = useResource<Store[]>("/stores");
  const storeId = Number(params.get("loja")) || stores.data?.[0]?.id || null;
  const store = stores.data?.find((item) => item.id === storeId);
  const stock = useResource<StockItem[]>(store ? `/stores/${store.id}/stock` : null);
  const [message, setMessage] = useState("");

  return (
    <div className="page">
      <header className="page-header">
        <div>
          <h1>Estoque por loja</h1>
          <p className="lead">
            Unidades reservadas já estão prometidas a uma transferência aprovada.
          </p>
        </div>
      </header>

      {stores.error && <Failure message={stores.error.message} retry={stores.refresh} />}

      <div className="chip-group" role="group" aria-label="Loja">
        {stores.data?.map((item) => (
          <button
            key={item.id}
            type="button"
            className="filter-chip"
            aria-pressed={item.id === store?.id}
            onClick={() => {
              setMessage("");
              router.replace(`${pathname}?loja=${item.id}`, { scroll: false });
            }}
          >
            {item.name}
          </button>
        ))}
      </div>

      {message && <Success message={message} onClose={() => setMessage("")} />}
      {stock.error && <Failure message={stock.error.message} retry={stock.refresh} />}

      {stores.loading || (stock.loading && !stock.data) ? (
        <Loading label="Carregando estoque…" />
      ) : store && stock.data?.length === 0 ? (
        <EmptyState
          title="Nenhum produto cadastrado nesta loja"
          text="Informe a contagem do primeiro produto pela API para começar a receber sugestões de reposição."
        />
      ) : store && stock.data ? (
        <section aria-label={`Estoque de ${store.name}`} className="panel table-panel">
          <table className="data-table">
            <thead>
              <tr>
                <th scope="col">Produto</th>
                <th scope="col" className="numeric">
                  Em estoque
                </th>
                <th scope="col" className="numeric">
                  Reservado
                </th>
                <th scope="col" className="numeric">
                  Disponível
                </th>
                <th scope="col" className="numeric">
                  Mínimo
                </th>
                <th scope="col">Situação</th>
                <th scope="col">
                  <span className="sr-only">Ações</span>
                </th>
              </tr>
            </thead>
            <tbody>
              {stock.data.map((item) => (
                <StockRow
                  key={`${item.productId}-${item.quantity}-${item.minimumQuantity}`}
                  item={item}
                  onSaved={(text) => {
                    setMessage(text);
                    stock.refresh();
                  }}
                />
              ))}
            </tbody>
          </table>
        </section>
      ) : null}

      <p className="field-hint page-hint">
        <Icon name="info" size={14} />
        <span>
          Para pedir unidades a outra loja, use{" "}
          <Link href="/transferencias/nova">Nova transferência</Link>.
        </span>
      </p>
    </div>
  );
}
