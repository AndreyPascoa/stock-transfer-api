import { Suspense } from "react";
import { Loading } from "@/components/feedback";
import { TransferWorkspace } from "@/features/transfers/components/transfer-workspace";

export default function TransfersPage() {
  return (
    <Suspense fallback={<Loading />}>
      <TransferWorkspace />
    </Suspense>
  );
}
