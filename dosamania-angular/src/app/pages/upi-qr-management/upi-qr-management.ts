import {
  Component,
  ChangeDetectionStrategy,
  ChangeDetectorRef,
  ElementRef,
  NgZone,
  OnInit,
  computed,
  inject,
  signal,
  viewChild
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { UpiQrService } from '../../services/upi-qr.service';
import { ApiService } from '../../services/api.service';
import { UpiQrCodeDto } from '../../models/dosamania.models';

@Component({
  selector: 'app-upi-qr-management',
  standalone: true,
  imports: [CommonModule, FormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'flex-1 min-h-0 w-full flex flex-col overflow-hidden'
  },
  templateUrl: './upi-qr-management.component.html'
})
export class UpiQrManagementComponent implements OnInit {
  readonly upiQrService = inject(UpiQrService);
  private readonly api = inject(ApiService);
  private readonly ngZone = inject(NgZone);
  private readonly cdr = inject(ChangeDetectorRef);

  readonly qrDialog = viewChild<ElementRef<HTMLDialogElement>>('qrDialog');
  readonly deleteDialog = viewChild<ElementRef<HTMLDialogElement>>('deleteDialog');
  readonly nameInput = viewChild<ElementRef<HTMLInputElement>>('qrNameInput');

  readonly isLoading = signal<boolean>(false);
  readonly isSaving = signal<boolean>(false);
  readonly isDeleting = signal<boolean>(false);
  readonly selectingId = signal<number | null>(null);
  readonly togglingId = signal<number | null>(null);
  readonly errorMessage = signal<string | null>(null);
  readonly formError = signal<string | null>(null);

  readonly editingQr = signal<UpiQrCodeDto | null>(null);
  readonly qrToDelete = signal<UpiQrCodeDto | null>(null);

  // Form state
  readonly formName = signal<string>('');
  readonly formImageUrl = signal<string>('');
  readonly formIsActive = signal<boolean>(true);
  readonly formIsSelected = signal<boolean>(false);

  readonly qrCodes = this.upiQrService.qrCodes;
  readonly activeSelectedQr = computed(() =>
    this.qrCodes().find(q => q.isActive && q.isSelected) ?? null
  );
  readonly activeCount = computed(() =>
    this.qrCodes().filter(q => q.isActive).length
  );

  ngOnInit(): void {
    this.loadQrCodes();
  }

  loadQrCodes(): void {
    this.isLoading.set(true);
    this.errorMessage.set(null);
    this.upiQrService.getAll().subscribe({
      next: () => this.isLoading.set(false),
      error: (err) => {
        this.isLoading.set(false);
        this.errorMessage.set(err?.error?.message || 'Failed to load UPI QR scanners.');
      }
    });
  }

  openAddModal(): void {
    this.editingQr.set(null);
    this.formName.set('');
    this.formImageUrl.set('');
    this.formIsActive.set(true);
    this.formIsSelected.set(!this.activeSelectedQr());
    this.formError.set(null);
    this.qrDialog()?.nativeElement.showModal();
    setTimeout(() => this.nameInput()?.nativeElement.focus(), 0);
  }

  openEditModal(qr: UpiQrCodeDto): void {
    this.editingQr.set(qr);
    this.formName.set(qr.name);
    this.formImageUrl.set(qr.imageUrl);
    this.formIsActive.set(qr.isActive);
    this.formIsSelected.set(qr.isSelected);
    this.formError.set(null);
    this.qrDialog()?.nativeElement.showModal();
    setTimeout(() => this.nameInput()?.nativeElement.focus(), 0);
  }

  closeFormModal(): void {
    const dialog = this.qrDialog()?.nativeElement;
    if (dialog?.open) {
      dialog.close();
      dialog.returnValue = '';
    }
    this.editingQr.set(null);
    this.formError.set(null);
  }

  onActiveToggleInForm(checked: boolean): void {
    this.formIsActive.set(checked);
    if (!checked) {
      this.formIsSelected.set(false);
    }
  }

  onFileSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    if (!input.files || input.files.length === 0) return;

    const file = input.files[0];
    if (!file.type.startsWith('image/')) {
      this.formError.set('Please select a valid image file (PNG, JPG, WEBP).');
      input.value = '';
      return;
    }

    if (file.size > 5 * 1024 * 1024) {
      this.formError.set('QR image file must be 5 MB or smaller.');
      input.value = '';
      return;
    }

    this.formError.set(null);
    const reader = new FileReader();
    reader.onload = (e: ProgressEvent<FileReader>) => {
      const rawDataUrl = e.target?.result as string;
      if (!rawDataUrl) return;

      const applyUrl = (url: string) => {
        this.ngZone.run(() => {
          this.formImageUrl.set(url);
          this.cdr.markForCheck();
        });
      };

      // Preserve crisp QR edges: keep smaller files directly, or scale down cleanly as PNG
      if (rawDataUrl.length <= 450_000) {
        applyUrl(rawDataUrl);
        return;
      }

      const img = new Image();
      img.onload = () => {
        try {
          const canvas = document.createElement('canvas');
          const maxDim = 900;
          let width = img.width;
          let height = img.height;

          if (width > maxDim || height > maxDim) {
            if (width > height) {
              height = Math.round((height * maxDim) / width);
              width = maxDim;
            } else {
              width = Math.round((width * maxDim) / height);
              height = maxDim;
            }
          }

          canvas.width = width;
          canvas.height = height;
          const ctx = canvas.getContext('2d');
          if (ctx) {
            ctx.imageSmoothingEnabled = false;
            ctx.fillStyle = '#ffffff';
            ctx.fillRect(0, 0, width, height);
            ctx.drawImage(img, 0, 0, width, height);
            applyUrl(canvas.toDataURL('image/png'));
          } else {
            applyUrl(rawDataUrl);
          }
        } catch {
          applyUrl(rawDataUrl);
        }
      };
      img.onerror = () => applyUrl(rawDataUrl);
      img.src = rawDataUrl;
    };
    reader.onloadend = () => {
      input.value = '';
    };
    reader.readAsDataURL(file);
  }

  saveQr(): void {
    const name = this.formName().trim();
    const imageUrl = this.formImageUrl().trim();
    const isActive = this.formIsActive();
    const isSelected = isActive && this.formIsSelected();

    if (!name) {
      this.formError.set('Please enter a name to identify this QR scanner.');
      this.nameInput()?.nativeElement.focus();
      return;
    }

    if (!imageUrl) {
      this.formError.set('Please upload a UPI QR code image.');
      return;
    }

    this.isSaving.set(true);
    this.formError.set(null);

    const editing = this.editingQr();
    if (editing) {
      this.upiQrService
        .update(editing.id, { name, imageUrl, isActive, isSelected })
        .subscribe({
          next: () => {
            this.isSaving.set(false);
            this.closeFormModal();
            this.api.showToast(`QR scanner '${name}' updated`);
          },
          error: (err) => {
            this.isSaving.set(false);
            this.formError.set(err?.error?.message || 'Failed to update UPI QR scanner.');
          }
        });
    } else {
      this.upiQrService
        .create({ name, imageUrl, isActive, isSelected })
        .subscribe({
          next: () => {
            this.isSaving.set(false);
            this.closeFormModal();
            this.api.showToast(`QR scanner '${name}' added`);
          },
          error: (err) => {
            this.isSaving.set(false);
            this.formError.set(err?.error?.message || 'Failed to add UPI QR scanner.');
          }
        });
    }
  }

  onRadioSelect(qr: UpiQrCodeDto): void {
    if (!qr.isActive) {
      this.api.showToast(`Activate '${qr.name}' before selecting it for UPI payments.`, 'error');
      return;
    }
    if (qr.isSelected || this.selectingId() === qr.id) {
      return;
    }

    this.selectingId.set(qr.id);
    this.upiQrService.select(qr.id).subscribe({
      next: () => {
        this.selectingId.set(null);
        this.api.showToast(`'${qr.name}' selected for UPI payments`);
      },
      error: (err) => {
        this.selectingId.set(null);
        this.api.showToast(err?.error?.message || 'Failed to select UPI QR scanner.', 'error');
      }
    });
  }

  toggleActive(qr: UpiQrCodeDto): void {
    if (this.togglingId() === qr.id) return;
    const nextActive = !qr.isActive;
    this.togglingId.set(qr.id);

    this.upiQrService.setActive(qr.id, nextActive).subscribe({
      next: () => {
        this.togglingId.set(null);
        this.api.showToast(
          nextActive ? `'${qr.name}' activated` : `'${qr.name}' set to inactive`
        );
      },
      error: (err) => {
        this.togglingId.set(null);
        this.api.showToast(err?.error?.message || 'Failed to update scanner status.', 'error');
      }
    });
  }

  confirmDelete(qr: UpiQrCodeDto): void {
    this.qrToDelete.set(qr);
    this.deleteDialog()?.nativeElement.showModal();
  }

  closeDeleteModal(): void {
    const dialog = this.deleteDialog()?.nativeElement;
    if (dialog?.open) {
      dialog.close();
      dialog.returnValue = '';
    }
    this.qrToDelete.set(null);
  }

  submitDelete(): void {
    const qr = this.qrToDelete();
    if (!qr) return;

    this.isDeleting.set(true);
    this.upiQrService.delete(qr.id).subscribe({
      next: () => {
        this.isDeleting.set(false);
        this.closeDeleteModal();
        this.api.showToast(`QR scanner '${qr.name}' deleted`);
      },
      error: (err) => {
        this.isDeleting.set(false);
        this.closeDeleteModal();
        this.api.showToast(err?.error?.message || 'Failed to delete UPI QR scanner.', 'error');
      }
    });
  }
}
