import { Suspense } from "react";
import { Loading } from "@/components/feedback";
import { TransferForm } from "@/features/transfers/components/transfer-form";

export default function NewTransferPage() {
  return (
    <Suspense fallback={<Loading />}>
      <TransferForm />
    </Suspense>
  );
}
