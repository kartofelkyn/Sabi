export interface EditTransferTransactionDto {
    sourceAccountId: number,
    destinationAccountId: number,
    amount: number,
    description: string,
    paymentDate: string
}