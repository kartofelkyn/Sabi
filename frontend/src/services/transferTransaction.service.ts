import { apiGet, apiPost, apiPut, apiDelete } from "@/lib/api";
import type { CreateTransferTransactionDto } from "@/types/transfer/CreateTransferTransactionDto";
import type { EditTransferTransactionDto } from "@/types/transfer/EditTransferTransactionDto";
import type { TransferTransactionResponseDto } from "@/types/transfer/TransferTransactionResponseDto";

const ENDPOINT = "TransferTransaction";

export async function getTransferTransaction(id: number): Promise<TransferTransactionResponseDto> {
    return apiGet<TransferTransactionResponseDto>(`${ENDPOINT}/${id}`);
}
export async function createTransferTransaction(
    data: CreateTransferTransactionDto
): Promise<TransferTransactionResponseDto> {
    return apiPost<TransferTransactionResponseDto>(`${ENDPOINT}`, data);
}

export async function updateTransferTransaction(
    id: number,
    data: EditTransferTransactionDto
): Promise<TransferTransactionResponseDto> {
    return apiPut<TransferTransactionResponseDto>(`${ENDPOINT}/${id}`, data);
}

export async function deleteTransferTransaction(
    id: number
): Promise<void> {
    return apiDelete(`${ENDPOINT}/${id}`);
}