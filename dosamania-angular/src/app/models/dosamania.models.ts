// --- API Response Types ---

export interface TableDto {
  id: number;
  name: string;
  status: string;
  activeOrderId: number | null;
  activeItemCount: number;
  activeTotal?: number;
  startedAt?: string | null;
}

export interface CategoryDto {
  id: number;
  name: string;
  sortOrder: number;
  productCount?: number;
}

export interface ProductDto {
  id: number;
  name: string;
  price: number;
  categoryId: number;
  categoryName: string;
  imageUrl?: string | null;
  isActive?: boolean;
}

export interface OrderDto {
  id: number;
  diningTableId: number | null;
  tableName: string;
  customerName?: string | null;
  status: string;
  createdAt: string;
  updatedAt: string | null;
  items: OrderItemDto[];
  subtotal: number;
}

export interface OrderItemDto {
  id: number;
  productId: number | null;
  isCustom?: boolean;
  productName: string;
  categoryName: string;
  quantity: number;
  deliveredQuantity?: number;
  unitPrice: number;
  lineTotal: number;
  note: string | null;
  isParcel: boolean;
}

export interface BillDto {
  id: number;
  orderId: number;
  diningTableId: number | null;
  tableName: string;
  customerName?: string | null;
  subtotal: number;
  tax: number;
  totalAmount: number;
  isPaid: boolean;
  paymentMethod: string | null;
  amountReceived: number | null;
  paidAt: string | null;
  createdAt: string;
  items: OrderItemDto[];
}

export interface ExpenseDto {
  id: number;
  description: string;
  amount: number;
  date: string;
}

export interface DailySummaryDto {
  date: string;
  totalRevenue: number;
  cashRevenue?: number;
  upiRevenue?: number;
  totalExpenses: number;
  netProfit: number;
  totalOrders: number;
  totalBills: number;
  paidBills: number;
  unpaidBills: number;
  averageOrderValue: number;
  topDishes: TopDishDto[];
  categoryBreakdown: CategoryRevenueDto[];
  hourlyOrders: HourlyOrderDto[];
}

export interface TopDishDto {
  productId: number;
  productName: string;
  categoryName: string;
  imageUrl?: string | null;
  totalQuantity: number;
  totalRevenue: number;
  dineInQuantity?: number;
  parcelQuantity?: number;
}

export interface CategoryRevenueDto {
  categoryName: string;
  revenue: number;
  itemCount: number;
}

export interface HourlyOrderDto {
  hour: number;
  orderCount: number;
  revenue: number;
}

export interface DateRangeReportDto {
  startDate: string;
  endDate: string;
  totalRevenue: number;
  cashRevenue?: number;
  upiRevenue?: number;
  totalExpenses: number;
  netProfit: number;
  dineInRevenue: number;
  dineInOrdersCount: number;
  dineInBillsCount: number;
  takeawayRevenue: number;
  takeawayOrdersCount: number;
  takeawayBillsCount: number;
  totalBillsCount: number;
  paidBillsCount: number;
  unpaidBillsCount: number;
  dailyBreakdown: DailyBreakdownDto[];
  topTrendingDishes: TopDishDto[];
  categoryBreakdown: CategoryRevenueDto[];
  expenses: ExpenseDto[];
}

export interface DailyBreakdownDto {
  date: string;
  totalRevenue: number;
  dineInRevenue: number;
  takeawayRevenue: number;
  totalExpenses: number;
  netProfit: number;
  totalBills: number;
  totalOrders: number;
}

// --- Request Types ---

export interface CreateCategoryRequest {
  name: string;
  sortOrder: number;
}

export interface UpdateCategoryRequest {
  name: string;
  sortOrder: number;
}

export interface CreateProductRequest {
  name: string;
  price: number;
  categoryId: number;
  imageUrl?: string | null;
}

export interface UpdateProductRequest {
  name: string;
  price: number;
  categoryId: number;
  imageUrl?: string | null;
  isActive: boolean;
}

export interface CreateOrderRequest {
  diningTableId: number | null;
}

export interface AddOrderItemRequest {
  productId?: number | null;
  customName?: string;
  customPrice?: number;
  quantity: number;
  note?: string;
  isParcel?: boolean;
}

export interface UpdateOrderItemRequest {
  quantity: number;
  note?: string;
  isParcel?: boolean;
  deliveredQuantity?: number;
}

export interface PayBillRequest {
  amountReceived: number;
  paymentMethod: string;
}

export interface UpdateBillPaymentMethodRequest {
  paymentMethod: string;
}

export interface CreateExpenseRequest {
  description: string;
  amount: number;
  date?: string | Date;
}

export interface DirectBillItemRequest {
  productId: number;
  quantity: number;
  note?: string | null;
}

export interface DirectTakeawayBillRequest {
  items: DirectBillItemRequest[];
  customerName?: string | null;
  amountReceived?: number;
  paymentMethod?: string;
  isPaid?: boolean;
}

export interface UpdateTakeawayBillItemsRequest {
  items: DirectBillItemRequest[];
  customerName?: string | null;
}

export interface PosSyncEvent {
  eventType:
    | 'TableStatusUpdated'
    | 'OrderCreated'
    | 'OrderItemsUpdated'
    | 'BillRequested'
    | 'OrderSentToCaptain'
    | 'BillCreated'
    | 'BillPaid'
    | 'DirectTakeawayBillCreated'
    | 'TablesAutoReleased'
    | 'TransactionsReset'
    | 'UpiQrCodesUpdated'
    | string;
  orderId?: number | null;
  billId?: number | null;
  diningTableId?: number | null;
  tableName?: string | null;
  originConnectionId?: string | null;
  occurredAtUtc: string;
}

export interface UpiQrCodeDto {
  id: number;
  name: string;
  imageUrl: string;
  isActive: boolean;
  isSelected: boolean;
  createdAt: string;
  updatedAt: string;
}

export interface CreateUpiQrCodeRequest {
  name: string;
  imageUrl: string;
  isActive: boolean;
  isSelected: boolean;
}

export interface UpdateUpiQrCodeRequest {
  name: string;
  imageUrl: string;
  isActive: boolean;
  isSelected?: boolean;
}
