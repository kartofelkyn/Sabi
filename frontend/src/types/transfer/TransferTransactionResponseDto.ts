export interface TransferTransactionResponseDto {
    id: number,
    sourceAccountId: number,
    transferAccountId: number,
    amount: number,
    description: string,
    paymentDate: string
}