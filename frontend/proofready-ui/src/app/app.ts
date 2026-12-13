
import { CommonModule } from '@angular/common';
import { HttpClient, HttpClientModule } from '@angular/common/http';
import { Component, OnInit, ChangeDetectorRef } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { firstValueFrom } from 'rxjs';

interface CaseRecord {
  id: string;
  caseNumber?: string;
  supplierName: string;
  buyerName: string;
  purchaseOrderAmount: number;
  invoiceAmount: number;
  amountReceived: number;
  status: string;
  createdAt?: string;
  isArchived?: boolean;
  documents?: DocumentRecord[];
}

interface DocumentRecord {
  id: string;
  transactionCaseId?: string;
  documentType: string;
  originalFileName: string;
  contentType?: string;
  fileSize?: number;
  uploadedAt?: string;
  createdAt?: string;
}

interface ExtractedData {
  documentType?: string;
  documentNumber?: string | null;
  purchaseOrderNumber?: string | null;
  supplierName?: string | null;
  buyerName?: string | null;
  documentDate?: string | null;
  dueDate?: string | null;
  orderAmount?: number | null;
  invoiceAmount?: number | null;
  paymentAmount?: number | null;
}

interface ExtractedDocument {
  id: string;
  originalFileName: string;
  extractedText: string;
  structuredData: ExtractedData | null;
}

interface ReconciliationFinding {
  title: string;
  description: string;
  severity: 'warning' | 'info' | 'success';
}

interface NewCase {
  supplierName: string;
  supplierGstin: string;
  buyerName: string;
  buyerGstin: string;
  buyerEmail: string;
  invoiceNumber: string;
  invoiceDate: string;
  invoiceAmount: string;
  paymentTerms: string;
  poNumber: string;
  poAmount: string;
  dueDate: string;
}

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [CommonModule, HttpClientModule, FormsModule],
  templateUrl: './app.html',
  styleUrl: './app.css'
})
export class App implements OnInit {

  private readonly apiUrl = 'http://localhost:5017/api/cases';

  currentPage = 'Dashboard';

  loading = false;
  creatingCase = false;
  loadingDetails = false;
  loadingDocuments = false;
  extractingDocuments = false;

  errorMessage = '';
  createError = '';
  createMessage = '';
  detailError = '';
  extractionError = '';

  cases: CaseRecord[] = [];

  selectedCase: CaseRecord | null = null;
  caseDetails: CaseRecord | null = null;

  caseDocuments: DocumentRecord[] = [];
  extractedDocuments: ExtractedDocument[] = [];
  reconciliationFindings: ReconciliationFinding[] = [];

  navItems = [
    { label: 'Dashboard', icon: 'dashboard' },
    { label: 'All Cases', icon: 'folder_open' },
    { label: 'Documents', icon: 'description' },
    { label: 'Reports', icon: 'assignment_turned_in' },
    { label: 'Settings', icon: 'settings' }
  ];

  newCase: NewCase = this.getEmptyCase();

  constructor(
    private http: HttpClient,
    private cdr: ChangeDetectorRef
  ) { }

  // INITIALIZATION

  ngOnInit(): void {
    this.loadCases();
  }

  // EMPTY CASE FORM

  private getEmptyCase(): NewCase {
    return {
      supplierName: 'ABC Components Pvt. Ltd.',
      supplierGstin: '',
      buyerName: '',
      buyerGstin: '',
      buyerEmail: '',
      invoiceNumber: '',
      invoiceDate: '',
      invoiceAmount: '',
      paymentTerms: 'Net 30',
      poNumber: '',
      poAmount: '',
      dueDate: ''
    };
  }

  // NAVIGATION

  selectPage(page: string): void {
    this.currentPage = page;

    if (page === 'Create New Case') {
      this.createError = '';
      this.createMessage = '';
    }

    if (page === 'Dashboard' || page === 'All Cases') {
      this.loadCases();
    }

    if (page !== 'Case Details') {
      this.detailError = '';
    }
  }

  // LOAD ALL CASES

  loadCases(): void {
    this.loading = true;
    this.errorMessage = '';

    this.http.get<CaseRecord[]>(this.apiUrl).subscribe({
      next: (data) => {
        this.cases = Array.isArray(data) ? data : [];

        if (this.selectedCase) {
          this.selectedCase =
            this.cases.find(c => c.id === this.selectedCase?.id) ||
            this.cases[0] ||
            null;
        } else {
          this.selectedCase = this.cases[0] || null;
        }

        this.loading = false;
      },
      error: (error) => {
        console.error('Unable to load cases:', error);

        this.errorMessage =
          'Unable to connect to the .NET API. Check that the backend is running on port 5017.';

        this.loading = false;
      }
    });
  }

  // DASHBOARD STATISTICS

  get totalCases(): number {
    return this.cases.length;
  }

  get openCases(): number {
    return this.cases.filter(c =>
      !['completed', 'closed', 'archived'].includes(
        (c.status || '').toLowerCase()
      )
    ).length;
  }

  get totalOutstanding(): number {
    return this.cases.reduce(
      (total, c) => total + this.outstanding(c),
      0
    );
  }

  get completedCases(): number {
    return this.cases.filter(c =>
      (c.status || '').toLowerCase() === 'completed'
    ).length;
  }

  // FINANCIAL CALCULATIONS

  outstanding(caseItem: CaseRecord): number {
    return Math.max(
      0,
      Number(caseItem.invoiceAmount || 0) -
      Number(caseItem.amountReceived || 0)
    );
  }

  // SELECT CASE

  selectCase(caseItem: CaseRecord): void {
    this.selectedCase = caseItem;
  }

  // OPEN CASE DETAILS

  openCase(caseItem: CaseRecord): void {
    this.selectedCase = caseItem;
    this.caseDetails = caseItem;

    this.caseDocuments = [];
    this.extractedDocuments = [];
    this.reconciliationFindings = [];

    this.detailError = '';
    this.extractionError = '';

    this.currentPage = 'Case Details';

    this.loadingDetails = true;
    this.loadingDocuments = true;

    const caseUrl = `${this.apiUrl}/${caseItem.id}`;

    // LOAD CASE INFORMATION

    this.http.get<CaseRecord>(caseUrl).subscribe({
      next: (data) => {
        this.caseDetails = data;
        this.selectedCase = data;
        this.loadingDetails = false;
        this.cdr.detectChanges();
      },
      error: (error) => {
        console.error('CASE API ERROR:', error);

        this.caseDetails = caseItem;
        this.loadingDetails = false;

        this.detailError =
          `Unable to load case details: ${error.status || ''} ${error.message || ''}`;

        this.cdr.detectChanges();
      }
    });

    // LOAD CASE DOCUMENTS

    this.http.get<DocumentRecord[]>(`${caseUrl}/documents`).subscribe({
      next: (documents) => {
        this.caseDocuments = Array.isArray(documents) ? documents : [];
        this.loadingDocuments = false;
        this.cdr.detectChanges();

        console.log('Documents loaded:', this.caseDocuments.length);
      },
      error: (error) => {
        console.error('DOCUMENT API ERROR:', error);

        this.caseDocuments = [];
        this.loadingDocuments = false;

        this.detailError =
          `Unable to load case documents: ${error.status || ''} ${error.message || ''}`;

        this.cdr.detectChanges();
      }
    });
  }

  // CURRENCY FORMATTING

  formatCurrency(value: number): string {
    return new Intl.NumberFormat('en-IN', {
      style: 'currency',
      currency: 'INR',
      maximumFractionDigits: 0
    }).format(Number(value) || 0);
  }

  // DATE FORMATTING

  formatDate(value?: string): string {
    if (!value) {
      return 'Not recorded';
    }

    const date = new Date(value);

    if (Number.isNaN(date.getTime())) {
      return 'Not recorded';
    }

    return new Intl.DateTimeFormat('en-IN', {
      day: '2-digit',
      month: 'short',
      year: 'numeric'
    }).format(date);
  }

  // CASE STATUS STYLING

  getStatusClass(status: string): string {
    const value = (status || '').toLowerCase();

    if (
      value.includes('complete') ||
      value.includes('verified') ||
      value.includes('closed')
    ) {
      return 'status-completed';
    }

    if (
      value.includes('review') ||
      value.includes('pending') ||
      value.includes('processing')
    ) {
      return 'status-processing';
    }

    return 'status-attention';
  }

  // CASE NUMBER

  getCaseNumber(caseItem: CaseRecord): string {
    return caseItem.caseNumber || caseItem.id;
  }

  // DOCUMENT TYPE

  getDocumentType(document: DocumentRecord): string {
    return String(document?.documentType || '').toLowerCase();
  }

  // CHECK WHETHER DOCUMENT EXISTS

  isDocumentUploaded(type: string): boolean {
    return this.caseDocuments.some(doc =>
      this.getDocumentType(doc) === type.toLowerCase()
    );
  }

  // GET DOCUMENT BY TYPE

  getDocument(type: string): DocumentRecord | null {
    return this.caseDocuments.find(doc =>
      this.getDocumentType(doc) === type.toLowerCase()
    ) || null;
  }

  // DOCUMENT FILE NAME

  getDocumentName(document: DocumentRecord | null): string {
    if (!document) {
      return 'Not uploaded';
    }

    return document.originalFileName || 'Uploaded document';
  }

  // DOCUMENT ID

  getDocumentId(document: DocumentRecord): string {
    return document?.id || '';
  }

  // TOTAL DOCUMENT COUNT

  get uploadedDocumentCount(): number {
    return this.caseDocuments.length;
  }

  // CASE WORKFLOW PROGRESS

  get progressStep(): number {
    if (!this.caseDetails) {
      return 1;
    }

    if (this.caseDocuments.length === 0) {
      return 1;
    }

    if (this.extractedDocuments.length > 0) {
      return 3;
    }

    return 2;
  }

  // EXTRACT INFORMATION FROM ALL UPLOADED DOCUMENTS

  async extractAllDocuments(): Promise<void> {
    if (!this.caseDetails || this.caseDocuments.length === 0) {
      this.extractionError =
        'Upload documents before extracting information.';
      return;
    }

    this.extractingDocuments = true;
    this.extractionError = '';
    this.extractedDocuments = [];
    this.reconciliationFindings = [];

    const caseId = this.caseDetails.id;

    try {
      const results = await Promise.all(
        this.caseDocuments.map(document =>
          firstValueFrom(
            this.http.get<ExtractedDocument>(
              `${this.apiUrl}/${caseId}/documents/${document.id}/text`
            )
          )
        )
      );

      this.extractedDocuments = results;

      this.buildReconciliation();

      console.log('EXTRACTION RESULTS:', this.extractedDocuments);
      console.log('RECONCILIATION:', this.reconciliationFindings);

    } catch (error) {
      console.error('Document extraction failed:', error);

      this.extractionError =
        'Unable to extract one or more documents. Check the API response and ensure the files are supported PDFs.';
    } finally {
      this.extractingDocuments = false;
      this.cdr.detectChanges();
    }
  }

  // RECONCILE EXTRACTED DOCUMENT INFORMATION

  buildReconciliation(): void {
    this.reconciliationFindings = [];

    const po = this.extractedDocuments.find(
      d => d.structuredData?.documentType === 'PurchaseOrder'
    )?.structuredData;

    const invoice = this.extractedDocuments.find(
      d => d.structuredData?.documentType === 'Invoice'
    )?.structuredData;

    const receipt = this.extractedDocuments.find(
      d => d.structuredData?.documentType === 'PaymentReceipt'
    )?.structuredData;

    // PURCHASE ORDER CHECK

    if (!po) {
      this.reconciliationFindings.push({
        title: 'Purchase order missing',
        description: 'A purchase order could not be extracted.',
        severity: 'warning'
      });
    }

    // INVOICE CHECK

    if (!invoice) {
      this.reconciliationFindings.push({
        title: 'Invoice missing',
        description: 'An invoice could not be extracted.',
        severity: 'warning'
      });
    }

    // PO VS INVOICE AMOUNT CHECK

    if (po && invoice) {
      const poAmount = Number(po.orderAmount ?? 0);
      const invoiceAmount = Number(invoice.invoiceAmount ?? 0);

      if (poAmount > 0 && invoiceAmount > 0) {
        const difference = invoiceAmount - poAmount;

        if (difference !== 0) {
          this.reconciliationFindings.push({
            title: 'PO and invoice amount mismatch',
            description:
              `Difference: ${this.formatCurrency(difference)}. Review the underlying documents.`,
            severity: 'warning'
          });
        } else {
          this.reconciliationFindings.push({
            title: 'PO and invoice amounts match',
            description: 'Both extracted amounts are equal.',
            severity: 'success'
          });
        }
      } else {
        this.reconciliationFindings.push({
          title: 'Amount comparison incomplete',
          description:
            'One or both document amounts could not be extracted.',
          severity: 'info'
        });
      }

      // PO REFERENCE CHECK

      if (
        po.purchaseOrderNumber &&
        invoice.purchaseOrderNumber
      ) {
        if (
          po.purchaseOrderNumber !== invoice.purchaseOrderNumber
        ) {
          this.reconciliationFindings.push({
            title: 'Purchase order reference mismatch',
            description:
              'The PO references in the documents differ.',
            severity: 'warning'
          });
        } else {
          this.reconciliationFindings.push({
            title: 'Purchase order reference matched',
            description:
              `Both documents reference ${po.purchaseOrderNumber}.`,
            severity: 'success'
          });
        }
      }
    }

    // PAYMENT RECEIPT CHECK

    if (receipt && invoice) {
      const payment = Number(receipt.paymentAmount ?? 0);
      const invoiceAmount = Number(invoice.invoiceAmount ?? 0);

      if (payment > 0 && invoiceAmount > 0) {
        this.reconciliationFindings.push({
          title: 'Payment evidence found',
          description:
            `${this.formatCurrency(payment)} recorded in the uploaded receipt against an invoice of ${this.formatCurrency(invoiceAmount)}.`,
          severity: 'info'
        });
      } else {
        this.reconciliationFindings.push({
          title: 'Payment comparison incomplete',
          description:
            'The payment or invoice amount could not be extracted.',
          severity: 'info'
        });
      }
    } else if (!receipt) {
      this.reconciliationFindings.push({
        title: 'Payment receipt missing',
        description:
          'No payment receipt was available for this review.',
        severity: 'warning'
      });
    }

    // DELIVERY EVIDENCE CHECK

    if (!this.isDocumentUploaded('DeliveryProof')) {
      this.reconciliationFindings.push({
        title: 'Delivery acknowledgement not uploaded',
        description:
          'Delivery evidence was not provided for this review.',
        severity: 'warning'
      });
    }
  }

  // CREATE NEW CASE

  createCase(): void {
    this.createError = '';
    this.createMessage = '';

    const supplierName = this.newCase.supplierName.trim();
    const buyerName = this.newCase.buyerName.trim();

    const invoiceAmount = Number(this.newCase.invoiceAmount);
    const poAmount = Number(this.newCase.poAmount || 0);

    if (
      !supplierName ||
      !buyerName ||
      !this.newCase.invoiceNumber.trim() ||
      !this.newCase.invoiceDate ||
      !this.newCase.invoiceAmount
    ) {
      this.createError =
        'Please complete all required fields.';
      return;
    }

    if (
      !Number.isFinite(invoiceAmount) ||
      invoiceAmount <= 0 ||
      !Number.isFinite(poAmount) ||
      poAmount < 0
    ) {
      this.createError =
        'Please enter valid transaction amounts.';
      return;
    }

    this.creatingCase = true;

    const payload = {
      supplierName,
      buyerName,
      purchaseOrderAmount: poAmount,
      invoiceAmount,
      amountReceived: 0
    };

    this.http.post(this.apiUrl, payload).subscribe({
      next: () => {
        this.creatingCase = false;

        this.createMessage =
          'Case created successfully!';

        this.newCase = this.getEmptyCase();
        this.currentPage = 'Dashboard';

        this.loadCases();
      },
      error: (error) => {
        console.error('Create case failed:', error);

        this.creatingCase = false;

        this.createError =
          error.error?.title ||
          error.error?.message ||
          'Unable to create case. Please check the .NET API.';
      }
    });
  }
}
