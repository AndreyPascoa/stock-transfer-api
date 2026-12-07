"use client";

import Link from "next/link";
import { useMemo, useState } from "react";
import { EmptyState, Failure, Loading } from "@/components/feedback";
import { Icon } from "@/components/icon";
import { formatUnits } from "@/lib/format";
import type { Store, Suggestion, Transfer } from "@/lib/types";
import { useResource } from "@/lib/use-resource";
import { filterSuggestions, summarize, waitingText } from "../model";
import { SuggestionCard } from "./suggestion-card";

export function ReplenishmentDashboard() {
  const suggestions = useResource<Suggestion[]>("/replenishment/suggestions");
  const transfers = useResource<Transfer[]>("/transfers");
  const stores = useResource<Store[]>("/stores");
  const [search, setSearch] = useState("");
  const [storeId, setStoreId] = useState("");

  const summary = useMemo(
    () => summarize(suggestions.data ?? [], transfers.data ?? []),
    [suggestions.data, transfers.data],
  );
  const visible = filterSuggestions(suggestions.data ?? [], search, storeId);
  const error = suggestions.error ?? transfers.error;

  return (
    <div className="page">
      <header className="page-header">
        <div>
          <h1>Reposição</h1>
          <p className="lead">
            Lojas abaixo do estoque mínimo e de onde trazer cada unidade.
          </p>
        </div>
        <Link href="/transferencias/nova" className="primary-button">
          <Icon name="plus" />
          Nova transferência
        </Link>
      </header>

      {error && (
        <Failure
          message={error.message}
          retry={() => {
            suggestions.refresh();
            transfers.refresh();
          }}
        />
      )}

      <section aria-label="Resumo" className="summary-grid">
        <a href="#sugestoes" className="summary-card">
          <span className="summary-label">Lojas abaixo do mínimo</span>
          <strong className="summary-value tone-danger">
            {summary.storesBelowMinimum}
          </strong>
          <span className="summary-hint">
            em {summary.productsBelowMinimum}{" "}
            {summary.productsBelowMinimum === 1 ? "produto" : "produtos"}
          </span>
        </a>
        <Link href="/transferencias?situacao=Requested" className="summary-card">
          <span className="summary-label">Aguardando aprovação</span>
          <strong className="summary-value tone-warning">
            {summary.waitingApproval}
          </strong>
          <span className="summary-hint">{waitingText(summary.oldestWaitingDays)}</span>
        </Link>
        <Link href="/transferencias?situacao=InTransit" className="summary-card">
          <span className="summary-label">Em trânsito</span>
          <strong className="summary-value tone-transit">{summary.inTransit}</strong>
          <span className="summary-hint">
            {formatUnits(summary.unitsInTransit)} a caminho
          </span>
        </Link>
        <div className="summary-card">
          <span className="summary-label">Sem origem disponível</span>
          <strong className="summary-value">{summary.toBuy}</strong>
          <span className="summary-hint">unidades para comprar</span>
        </div>
      </section>

      <section id="sugestoes" aria-labelledby="sugestoes-titulo" className="panel">
        <div className="panel-header">
          <h2 id="sugestoes-titulo">Sugestões de reposição</h2>
          <div className="toolbar">
            <label className="search-field">
              <Icon name="search" size={16} />
              <input
                type="search"
                placeholder="Buscar produto ou SKU"
                aria-label="Buscar produto ou SKU"
                value={search}
                onChange={(event) => setSearch(event.target.value)}
              />
            </label>
            <select
              aria-label="Filtrar por loja"
              className="select"
              value={storeId}
              onChange={(event) => setStoreId(event.target.value)}
            >
              <option value="">Todas as lojas</option>
              {stores.data?.map((store) => (
                <option key={store.id} value={store.id}>
                  {store.name}
                </option>
              ))}
            </select>
          </div>
        </div>

        <div className="panel-body">
          {suggestions.loading && !suggestions.data ? (
            <Loading label="Calculando sugestões…" />
          ) : suggestions.data?.length === 0 ? (
            <EmptyState
              title="Todas as lojas estão acima do mínimo"
              text="Quando alguma loja precisar de estoque, a sugestão aparece aqui."
            />
          ) : visible.length === 0 ? (
            <EmptyState
              title="Nenhuma sugestão encontrada"
              text="Tente outro termo de busca ou escolha todas as lojas."
            />
          ) : (
            <ul className="suggestion-list">
              {visible.map((suggestion) => (
                <li key={`${suggestion.productId}-${suggestion.storeId}`}>
                  <SuggestionCard suggestion={suggestion} />
                </li>
              ))}
            </ul>
          )}
        </div>
      </section>
    </div>
  );
}
