// Shapes returned by the Stock Transfer API (camelCase JSON, enums as strings).

export type Store = { id: number; code: string; name: string; city: string };

export type Product = { id: number; sku: string; name: string };

export type StockItem = {
  storeId: number;
  productId: number;
  sku: string;
  product: string;
  quantity: number;
  reserved: number;
  available: number;
  minimumQuantity: number;
  belowMinimum: boolean;
};

export type ProductStock = {
  storeId: number;
  store: string;
  city: string;
  quantity: number;
  reserved: number;
  available: number;
  minimumQuantity: number;
  pendingOutgoing: number;
  canSend: number;
  surplus: number;
};

export type TransferStatus =
  | "Requested"
  | "Approved"
  | "InTransit"
  | "Received"
  | "Rejected"
  | "Cancelled";

export type TransferEvent = {
  status: TransferStatus;
  occurredAt: string;
  note: string | null;
};

export type Transfer = {
  id: number;
  productId: number;
  sku: string;
  originStoreId: number;
  originStore: string;
  destinationStoreId: number;
  destinationStore: string;
  quantity: number;
  status: TransferStatus;
  requestedAt: string;
  updatedAt: string;
  history: TransferEvent[];
};

export type SuggestedSource = {
  originStoreId: number;
  originStore: string;
  city: string;
  sameCity: boolean;
  quantity: number;
};

export type Suggestion = {
  productId: number;
  sku: string;
  product: string;
  storeId: number;
  store: string;
  available: number;
  incoming: number;
  minimumQuantity: number;
  shortage: number;
  sources: SuggestedSource[];
  uncovered: number;
};
