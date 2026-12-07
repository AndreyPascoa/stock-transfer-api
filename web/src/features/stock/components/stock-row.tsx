"use client";

import Link from "next/link";
import { useState, type FormEvent } from "react";
import { Icon } from "@/components/icon";
import { ApiError, request } from "@/lib/api-client";
import type { StockItem } from "@/lib/types";

function StockStatus({ item }: { item: StockItem }) {
  const surplus = item.available - item.minimumQuantity;
  if (item.belowMinimum)
    return (
      <span className="badge tone-danger-soft">
        <Icon name="down" size={14} />
        Abaixo do mínimo
      </span>
    );
  if (surplus > 0)
    return (
      <span className="badge tone-info-soft">
        <Icon name="up" size={14} />
        Sobra de {surplus}
      </span>
    );
  return (
    <span className="badge tone-success-soft">
      <Icon name="check" size={14} />
      Ok
    </span>
  );
}

export function StockRow({
  item,
  onSaved,
}: {
  item: StockItem;
  onSaved: (message: string) => void;
}) {
  const [editing, setEditing] = useState(false);
  const [quantity, setQuantity] = useState(String(item.quantity));
  const [minimum, setMinimum] = useState(String(item.minimumQuantity));
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState("");
  const count = Number(quantity);
  const min = Number(minimum);
  const invalid =
    quantity === "" || minimum === "" || !Number.isInteger(count) || !Number.isInteger(min) ||
    count < 0 || min < 0;
  const belowReserved = !invalid && count < item.reserved;

  async function save(event: FormEvent) {
    event.preventDefault();
    if (invalid || belowReserved) return;
    setSaving(true);
    setError("");
    try {
      await request(`/stores/${item.storeId}/stock/${item.productId}`, {
        method: "PUT",
        body: { quantity: count, minimumQuantity: min },
      });
      onSaved(`Contagem de ${item.sku} atualizada.`);
    } catch (failure) {
      setError(failure instanceof ApiError ? failure.message : "Não foi possível salvar.");
      setSaving(false);
    }
  }

  const product = (
    <td>
      <strong>{item.sku}</strong>
      <span className="muted block">{item.product}</span>
    </td>
  );

  if (editing)
    return (
      <tr className="editing">
        {product}
        <td colSpan={6}>
          <form className="inline-form" onSubmit={save}>
            <label className="field compact">
              Contagem
              <input
                type="number"
                min={0}
                inputMode="numeric"
                value={quantity}
                autoFocus
                aria-invalid={invalid || belowReserved}
                onChange={(event) => setQuantity(event.target.value)}
              />
            </label>
            <label className="field compact">
              Mínimo
              <input
                type="number"
                min={0}
                inputMode="numeric"
                value={minimum}
                aria-invalid={invalid}
                onChange={(event) => setMinimum(event.target.value)}
              />
            </label>
            <div className="button-row">
              <button type="submit" className="primary-button small" disabled={saving}>
                {saving ? "Salvando…" : "Salvar"}
              </button>
              <button
                type="button"
                className="secondary-button small"
                disabled={saving}
                onClick={() => setEditing(false)}
              >
                Cancelar
              </button>
            </div>
            <p className="inline-message" role={error || belowReserved ? "alert" : undefined}>
              {error ||
                (belowReserved
                  ? `A contagem não pode ser menor que as ${item.reserved} unidades reservadas.`
                  : invalid
                    ? "Use números inteiros a partir de 0."
                    : "")}
            </p>
          </form>
        </td>
      </tr>
    );

  return (
    <tr>
      {product}
      <td className="numeric">{item.quantity}</td>
      <td className="numeric muted">{item.reserved}</td>
      <td className="numeric">
        <strong>{item.available}</strong>
      </td>
      <td className="numeric muted">{item.minimumQuantity}</td>
      <td>
        <StockStatus item={item} />
      </td>
      <td className="actions">
        {item.belowMinimum && (
          <Link
            className="text-button"
            href={`/transferencias/nova?produto=${item.productId}&destino=${item.storeId}`}
            aria-label={`Pedir reposição de ${item.sku}`}
          >
            Pedir reposição
          </Link>
        )}
        <button
          type="button"
          className="secondary-button small"
          aria-label={`Ajustar contagem de ${item.sku}`}
          onClick={() => setEditing(true)}
        >
          Ajustar contagem
        </button>
      </td>
    </tr>
  );
}
