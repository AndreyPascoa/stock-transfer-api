import { formatUnits } from "@/lib/format";
import type { ProductStock, Store } from "@/lib/types";

export type OriginOption = ProductStock & { sameCity: boolean; suggested: boolean };

// Stores that hold the product, except the destination. The suggested one follows
// the same rule as the API planner: same city first, then the largest surplus.
export function originOptions(
  stock: ProductStock[],
  destination: Store | undefined,
): OriginOption[] {
  const options = stock
    .filter((item) => item.storeId !== destination?.id)
    .map((item) => ({
      ...item,
      sameCity: Boolean(destination) && item.city === destination?.city,
      suggested: false,
    }))
    .sort(
      (a, b) =>
        Number(b.surplus > 0 && b.sameCity) - Number(a.surplus > 0 && a.sameCity) ||
        b.surplus - a.surplus ||
        a.store.localeCompare(b.store),
    );
  if (options[0]?.surplus > 0) options[0].suggested = true;
  return options;
}

export function shortageOf(stock: ProductStock[], destinationId: number | null) {
  const item = stock.find((entry) => entry.storeId === destinationId);
  return item ? Math.max(0, item.minimumQuantity - item.available) : 0;
}

export type QuantityCheck =
  | { level: "error"; message: string }
  | { level: "warning"; message: string }
  | { level: "ok"; message: string };

// The API accepts up to what is available; going below the origin's minimum is
// allowed, but the person has to see it before asking.
export function checkQuantity(quantity: number, origin: OriginOption | undefined): QuantityCheck {
  if (!origin) return { level: "error", message: "Escolha a loja de origem." };
  if (!Number.isInteger(quantity) || quantity < 1)
    return { level: "error", message: "Informe uma quantidade de pelo menos 1 unidade." };
  if (quantity > origin.canSend)
    return {
      level: "error",
      message: `${origin.store} só pode enviar ${origin.canSend} unidades.`,
    };
  if (quantity > origin.surplus)
    return {
      level: "warning",
      message: `${origin.store} vai ficar com ${formatUnits(origin.canSend - quantity)}, abaixo do mínimo de ${origin.minimumQuantity}.`,
    };
  return {
    level: "ok",
    message: `Até ${formatUnits(origin.surplus)} podem sair de ${origin.store} sem ficar abaixo do mínimo. As unidades são reservadas quando a transferência for aprovada.`,
  };
}

export function originDetail(origin: OriginOption) {
  const parts = [`${origin.available} disponíveis`, `mínimo ${origin.minimumQuantity}`];
  if (origin.pendingOutgoing > 0) parts.push(`${origin.pendingOutgoing} já pedidas`);
  if (origin.canSend === 0) parts.push("não pode enviar");
  else if (origin.surplus === 0) parts.push("abaixo do mínimo se enviar");
  return parts.join(" · ");
}
