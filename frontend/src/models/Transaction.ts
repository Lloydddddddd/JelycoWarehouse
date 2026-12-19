export interface Transaction {
  id: number;

  itemId: number;

  itemName: string;

  quantity: number;

  type: string;

  date: string;

  reference?: string;

  recordedBy?: string;
}