import Link from "next/link";
import { Icon } from "@/components/icon";
import { formatUnits } from "@/lib/format";
import type { Suggestion } from "@/lib/types";
import { newTransferLink } from "../model";

export function SuggestionCard({ suggestion }: { suggestion: Suggestion }) {
  const level = Math.min(
    100,
    Math.round((suggestion.available / suggestion.minimumQuantity) * 100),
  );
  const first = suggestion.sources[0];

  return (
    <article
      className="suggestion-card"
      aria-label={`${suggestion.store}: ${suggestion.sku}`}
    >
      <div className="suggestion-need">
        <span className="eyebrow">
          {suggestion.sku} · {suggestion.product}
        </span>
        <h3>{suggestion.store}</h3>
        <div className="level">
          <div
            className="level-track"
            role="img"
            aria-label={`${suggestion.available} de ${suggestion.minimumQuantity} unidades do mínimo`}
          >
            <div className="level-fill" style={{ width: `${level}%` }} />
          </div>
          <span>
            <strong>{suggestion.available}</strong> / {suggestion.minimumQuantity} mín.
          </span>
        </div>
        <span className="shortage">
          Faltam {formatUnits(suggestion.shortage)}
          {suggestion.incoming > 0 &&
            ` (já descontadas ${suggestion.incoming} a caminho)`}
        </span>
      </div>

      <div className="suggestion-sources">
        <span className="field-hint">Trazer de</span>
        {suggestion.sources.map((source, index) => (
          <div className="source-row" key={source.originStoreId}>
            <span>
              <strong>{source.originStore}</strong>{" "}
              {source.sameCity ? (
                <span className="chip chip-success">
                  <Icon name="pin" size={12} />
                  mesma cidade
                </span>
              ) : (
                <span className="muted">outra cidade</span>
              )}
            </span>
            <span className="source-actions">
              <strong>{formatUnits(source.quantity)}</strong>
              {index > 0 && (
                <Link
                  className="text-button"
                  href={newTransferLink(suggestion, source.originStoreId, source.quantity)}
                >
                  Solicitar
                </Link>
              )}
            </span>
          </div>
        ))}
        {suggestion.uncovered > 0 && (
          <div className="buy-row">
            <Icon name="warning" size={16} />
            <span>
              <strong>{formatUnits(suggestion.uncovered)}</strong> sem loja com
              sobra: precisa comprar
            </span>
          </div>
        )}
      </div>

      {first ? (
        <Link
          className="primary-button"
          href={newTransferLink(suggestion, first.originStoreId, first.quantity)}
          aria-label={`Solicitar transferência de ${first.quantity} unidades de ${first.originStore} para ${suggestion.store}`}
        >
          Solicitar transferência
        </Link>
      ) : (
        <span className="muted no-source">Nenhuma loja pode enviar</span>
      )}
    </article>
  );
}
