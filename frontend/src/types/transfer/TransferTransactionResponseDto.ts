export interface TransferTransactionResponseDto {
    id: number,
    sourceAccountId: number,
    destinationAccountId: number,
    amount: number,
    description: string,
    paymentDate: string
}