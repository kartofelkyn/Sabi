export interface CreateTransferTransactionDto {
    sourceAccountId: number,
    destinationAccountId: number,
    amount: number,
    description: string,
    paymentDate: string
}