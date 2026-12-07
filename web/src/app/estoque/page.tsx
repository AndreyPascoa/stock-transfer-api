import { Suspense } from "react";
import { Loading } from "@/components/feedback";
import { StockWorkspace } from "@/features/stock/components/stock-workspace";

export default function StockPage() {
  return (
    <Suspense fallback={<Loading />}>
      <StockWorkspace />
    </Suspense>
  );
}
