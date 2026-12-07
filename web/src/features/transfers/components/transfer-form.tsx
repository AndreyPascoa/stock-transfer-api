"use client";

import Link from "next/link";
import { useRouter, useSearchParams } from "next/navigation";
import { useState, type FormEvent } from "react";
import { Failure, Loading } from "@/components/feedback";
import { Icon } from "@/components/icon";
import { ApiError, request } from "@/lib/api-client";
import { formatUnits } from "@/lib/format";
import type { Product, ProductStock, Store, Transfer } from "@/lib/types";
import { useResource } from "@/lib/use-resource";
import { checkQuantity, originDetail, originOptions, shortageOf } from "../form-model";

function numberParam(value: string | null) {
  const parsed = Number(value);
  return Number.isInteger(parsed) && parsed > 0 ? parsed : null;
}

export function TransferForm() {
  const params = useSearchParams();
  const router = useRouter();
  const products = useResource<Product[]>("/products");
  const stores = useResource<Store[]>("/stores");

  const [productId, setProductId] = useState(numberParam(params.get("produto")));
  const [destinationId, setDestinationId] = useState(numberParam(params.get("destino")));
  const [originId, setOriginId] = useState(numberParam(params.get("origem")));
  const [quantity, setQuantity] = useState(numberParam(params.get("quantidade")) ?? 1);
  const [note, setNote] = useState("");
  const [submitted, setSubmitted] = useState(false);
  const [sending, setSending] = useState(false);
  const [error, setError] = useState("");

  const stock = useResource<ProductStock[]>(productId ? `/products/${productId}/stock` : null);
  const destination = stores.data?.find((store) => store.id === destinationId);
  const options = originOptions(stock.data ?? [], destination);
  const origin = options.find((option) => option.storeId === originId);
  const product = products.data?.find((item) => item.id === productId);
  const shortage = shortageOf(stock.data ?? [], destinationId);
  const check = checkQuantity(quantity, origin);
  const ready = Boolean(product && destination) && check.level !== "error";

  function chooseProduct(value: string) {
    setProductId(numberParam(value));
    setOriginId(null);
  }

  function chooseDestination(value: string) {
    const id = numberParam(value);
    setDestinationId(id);
    if (id === originId) setOriginId(null);
  }

  async function submit(event: FormEvent) {
    event.preventDefault();
    setSubmitted(true);
    if (!ready || !origin || !productId || !destinationId) return;
    setSending(true);
    setError("");
    try {
      const created = await request<Transfer>("/transfers", {
        body: {
          productId,
          originStoreId: origin.storeId,
          destinationStoreId: destinationId,
          quantity,
          note: note.trim() || null,
        },
      });
      window.dispatchEvent(new Event("transfers-changed"));
      router.push(`/transferencias?id=${created.id}&criada=1`);
    } catch (failure) {
      setError(
        failure instanceof ApiError
          ? failure.message
          : "Não foi possível solicitar a transferência. Tente novamente.",
      );
      setSending(false);
    }
  }

  if (products.loading || stores.loading) return <Loading />;
  const loadError = products.error ?? stores.error;
  if (loadError)
    return (
      <Failure
        message={loadError.message}
        retry={() => {
          products.refresh();
          stores.refresh();
        }}
      />
    );

  return (
    <div className="page narrow">
      <Link href="/transferencias" className="back-link">
        <Icon name="back" size={16} />
        Voltar para transferências
      </Link>
      <header>
        <h1>Nova transferência</h1>
        <p className="lead">
          Escolha o produto e a loja que precisa dele. Mostramos quem pode enviar.
        </p>
      </header>

      <form className="panel form" onSubmit={submit} noValidate>
        <fieldset>
          <legend>1 · O que e para onde</legend>
          <div className="form-grid">
            <label className="field">
              Produto
              <select
                className="select"
                value={productId ?? ""}
                onChange={(event) => chooseProduct(event.target.value)}
                aria-invalid={submitted && !product}
                required
              >
                <option value="">Escolha um produto</option>
                {products.data?.map((item) => (
                  <option key={item.id} value={item.id}>
                    {item.sku} · {item.name}
                  </option>
                ))}
              </select>
            </label>
            <label className="field">
              Loja de destino
              <select
                className="select"
                value={destinationId ?? ""}
                onChange={(event) => chooseDestination(event.target.value)}
                aria-invalid={submitted && !destination}
                required
              >
                <option value="">Escolha a loja que precisa</option>
                {stores.data?.map((store) => {
                  const item = stock.data?.find((entry) => entry.storeId === store.id);
                  return (
                    <option key={store.id} value={store.id}>
                      {store.name}
                      {item ? ` · ${item.available} de ${item.minimumQuantity} mín.` : ""}
                    </option>
                  );
                })}
              </select>
            </label>
          </div>
        </fieldset>

        <fieldset>
          <legend>2 · De onde vem</legend>
          {!productId || !destination ? (
            <p className="field-hint">
              Escolha o produto e o destino para ver as lojas que podem enviar.
            </p>
          ) : stock.loading ? (
            <Loading label="Buscando estoque das lojas…" />
          ) : stock.error ? (
            <Failure message={stock.error.message} retry={stock.refresh} />
          ) : options.length === 0 ? (
            <p className="field-hint">Nenhuma outra loja tem este produto em estoque.</p>
          ) : (
            <div className="origin-list" role="radiogroup" aria-label="Loja de origem">
              {options.map((option) => {
                const selected = option.storeId === originId;
                return (
                  <label
                    key={option.storeId}
                    className={`origin-option${selected ? " selected" : ""}${option.canSend === 0 ? " disabled" : ""}`}
                  >
                    <input
                      type="radio"
                      name="origin"
                      value={option.storeId}
                      checked={selected}
                      disabled={option.canSend === 0}
                      onChange={() => setOriginId(option.storeId)}
                    />
                    <span className="origin-text">
                      <span className="origin-name">
                        {option.store}
                        {option.sameCity && (
                          <span className="chip chip-success">mesma cidade</span>
                        )}
                        {option.suggested && <span className="chip chip-info">sugerida</span>}
                      </span>
                      <span className="muted">{originDetail(option)}</span>
                    </span>
                    <span className="origin-amount">
                      <strong>{formatUnits(option.surplus)}</strong>
                      <span className="muted">sobrando</span>
                    </span>
                  </label>
                );
              })}
            </div>
          )}
        </fieldset>

        <fieldset>
          <legend>3 · Quantidade</legend>
          <div className="quantity-row">
            <div className={`stepper${submitted && check.level === "error" ? " invalid" : ""}`}>
              <button
                type="button"
                aria-label="Diminuir quantidade"
                onClick={() => setQuantity((value) => Math.max(1, value - 1))}
              >
                −
              </button>
              <input
                id="quantidade"
                type="number"
                inputMode="numeric"
                min={1}
                aria-label="Quantidade"
                aria-describedby="quantidade-ajuda"
                aria-invalid={check.level === "error" && Boolean(origin)}
                value={Number.isNaN(quantity) ? "" : quantity}
                onChange={(event) => setQuantity(event.target.valueAsNumber)}
              />
              <button
                type="button"
                aria-label="Aumentar quantidade"
                onClick={() => setQuantity((value) => (Number.isNaN(value) ? 1 : value + 1))}
              >
                +
              </button>
            </div>
            {shortage > 0 && (
              <button
                type="button"
                className="secondary-button"
                onClick={() => setQuantity(shortage)}
              >
                Usar o que falta ({shortage})
              </button>
            )}
          </div>
          <p
            id="quantidade-ajuda"
            className={`quantity-help level-${origin || submitted ? check.level : "ok"}`}
            aria-live="polite"
          >
            {(origin || submitted) && check.level !== "ok" && <Icon name="warning" size={16} />}
            {origin || submitted
              ? check.message
              : "Escolha a origem para ver quanto ela pode enviar."}
          </p>
        </fieldset>

        <label className="field">
          <span>
            Observação <span className="muted">(opcional)</span>
          </span>
          <textarea
            rows={2}
            maxLength={500}
            placeholder="Ex.: promoção de fim de semana"
            value={note}
            onChange={(event) => setNote(event.target.value)}
          />
        </label>

        {error && <Failure message={error} />}

        <div className="form-footer">
          <p>
            {ready && origin && product && destination
              ? `${formatUnits(quantity)} de ${product.sku} · ${origin.store} → ${destination.name}`
              : "Preencha os passos acima para solicitar."}
          </p>
          <div className="button-row">
            <Link href="/transferencias" className="secondary-button">
              Cancelar
            </Link>
            <button type="submit" className="primary-button" disabled={sending}>
              {sending ? "Solicitando…" : "Solicitar transferência"}
            </button>
          </div>
        </div>
      </form>
    </div>
  );
}
