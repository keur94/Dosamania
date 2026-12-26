import { Component, inject, OnInit, signal, computed, ChangeDetectorRef } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ApiService } from '../../services/api.service';
import { LoadingService } from '../../services/loading.service';
import { ProductDto, CategoryDto, CreateProductRequest, UpdateProductRequest, CreateCategoryRequest, UpdateCategoryRequest } from '../../models/dosamania.models';
import { matchesNormalizedSearch, normalizeSearchText } from '../../utils/search.util';

export interface PresetImage {
  label: string;
  url: string;
}

@Component({
  selector: 'app-menu-management',
  standalone: true,
  imports: [CommonModule, FormsModule],
  host: {
    class: 'flex-1 min-h-0 w-full flex flex-col overflow-hidden'
  },
  templateUrl: './menu-management.component.html',
  styleUrl: './menu-management.component.css'
})
export class MenuManagementComponent implements OnInit {
  api = inject(ApiService);
  loading = inject(LoadingService);
  private cdr = inject(ChangeDetectorRef);

  activeTab = signal<'dishes' | 'categories'>('dishes');
  searchQuery = signal<string>('');
  filterCategory = signal<string>('ALL');

  // Modals state
  showProductModal = signal<boolean>(false);
  editingProduct = signal<ProductDto | null>(null);
  showCategoryModal = signal<boolean>(false);
  editingCategory = signal<CategoryDto | null>(null);
  isSaving = signal<boolean>(false);

  // Forms state
  productForm = {
    name: '',
    price: 150,
    categoryId: 1,
    imageUrl: '/images/dishes/masala_dosa.jpg',
    isActive: true
  };

  categoryForm = {
    name: '',
    sortOrder: 1
  };

  presetImages: PresetImage[] = [
    { label: 'Masala', url: '/images/dishes/masala_dosa.jpg' },
    { label: 'Mysore', url: '/images/dishes/mysore_dosa.jpg' },
    { label: 'Cheese', url: '/images/dishes/cheese_dosa.jpg' },
    { label: 'Paneer', url: '/images/dishes/paneer_dosa.jpg' },
    { label: 'Spring Roll', url: '/images/dishes/spring_roll.jpg' },
    { label: 'Matka', url: '/images/dishes/matka_dosa.jpg' },
    { label: 'Paper', url: '/images/dishes/paper_dosa.jpg' },
    { label: 'Special', url: '/images/dishes/special_dosa.jpg' },
    { label: 'Pav Bhaji', url: '/images/dishes/pav_bhaji.jpg' },
    { label: 'Chinese', url: '/images/dishes/chinese.jpg' },
    { label: 'Soup', url: '/images/dishes/soup.jpg' },
    { label: 'Rice', url: '/images/dishes/rice.jpg' },
    { label: 'Drinks', url: '/images/dishes/cold_drinks.jpg' },
    { label: 'Papad', url: '/images/dishes/salad_papad.jpg' }
  ];

  filteredDishes = computed(() => {
    let list = this.api.products();
    const q = normalizeSearchText(this.searchQuery());
    const cat = this.filterCategory();

    if (cat && cat !== 'ALL') {
      list = list.filter(p => p.categoryName === cat);
    }
    if (q) {
      list = list.filter(p => matchesNormalizedSearch(q, p.name, p.categoryName));
    }
    return list;
  });

  ngOnInit(): void {
    this.api.loadProducts();
    this.api.loadCategories();
  }

  getFallbackDishImage(p: ProductDto): string {
    const name = (p.name || '').toUpperCase();
    const cat = (p.categoryName || '').toUpperCase();

    if (name.includes('MATKA')) return '/images/dishes/matka_dosa.jpg';
    if (name.includes('SPRING ROLL') || name.includes('JINI') || name.includes('ROLL')) return '/images/dishes/spring_roll.jpg';
    if (name.includes('PANEER') || name.includes('PALAK')) return '/images/dishes/paneer_dosa.jpg';
    if (name.includes('CHEESE') || name.includes('PIZZA') || name.includes('CHIPS') || name.includes('KURKURE')) return '/images/dishes/cheese_dosa.jpg';
    if (name.includes('MYSORE')) return '/images/dishes/mysore_dosa.jpg';

    if (cat.includes('SPECIAL')) return '/images/dishes/special_dosa.jpg';
    if (cat.includes('FANCY')) return '/images/dishes/cheese_dosa.jpg';
    if (cat.includes('MASALA')) return '/images/dishes/masala_dosa.jpg';
    if (cat.includes('PAPER')) return '/images/dishes/paper_dosa.jpg';
    if (cat.includes('PAV BHAJI')) return '/images/dishes/pav_bhaji.jpg';
    if (cat.includes('SOUP')) return '/images/dishes/soup.jpg';
    if (cat.includes('RICE')) return '/images/dishes/rice.jpg';
    if (cat.includes('SURTI MYSORE')) return '/images/dishes/mysore_dosa.jpg';
    if (cat.includes('CHINESE')) return '/images/dishes/chinese.jpg';
    if (cat.includes('COLD DRINKS')) return '/images/dishes/cold_drinks.jpg';
    if (cat.includes('SALAD') || cat.includes('PAPAD')) return '/images/dishes/salad_papad.jpg';

    return '/images/dishes/masala_dosa.jpg';
  }

  onImageError(event: Event, p?: ProductDto): void {
    const target = event.target as HTMLImageElement;
    if (target) {
      if (p) {
        const fallback = this.getFallbackDishImage(p);
        if (target.src !== fallback && !target.src.endsWith(fallback)) {
          target.src = fallback;
          return;
        }
      }
      target.style.display = 'none';
      const fallback = target.nextElementSibling as HTMLElement;
      if (fallback) {
        fallback.classList.remove('hidden');
        fallback.classList.add('flex');
      }
    }
  }

  onFileSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    if (!input.files || input.files.length === 0) {
      return;
    }
    const file = input.files[0];
    if (!file.type.startsWith('image/')) {
      this.api.showToast('Please select a valid image file (JPG, PNG, WEBP)', 'error');
      return;
    }

    const reader = new FileReader();
    reader.onload = (e: ProgressEvent<FileReader>) => {
      const rawDataUrl = e.target?.result as string;
      if (!rawDataUrl) return;

      this.productForm.imageUrl = rawDataUrl;
      this.cdr.markForCheck();
      this.api.showToast('Photo loaded from local device! ✓');

      // Optimize with canvas if supported
      const img = new Image();
      img.onload = () => {
        try {
          const canvas = document.createElement('canvas');
          let width = img.width;
          let height = img.height;
          const maxDim = 800;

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
            ctx.drawImage(img, 0, 0, width, height);
            this.productForm.imageUrl = canvas.toDataURL('image/jpeg', 0.82);
            this.cdr.markForCheck();
          }
        } catch {}
      };
      img.src = rawDataUrl;
    };
    reader.readAsDataURL(file);
    input.value = '';
  }

  clearSelectedImage(): void {
    this.productForm.imageUrl = '';
    this.cdr.markForCheck();
  }

  // --- Product Modal Handlers ---
  openAddProductModal(): void {
    const firstCat = this.api.categories()[0]?.id || 1;
    this.editingProduct.set(null);
    this.productForm = {
      name: '',
      price: 150,
      categoryId: firstCat,
      imageUrl: '/images/dishes/masala_dosa.jpg',
      isActive: true
    };
    this.showProductModal.set(true);
  }

  openEditProductModal(p: ProductDto): void {
    this.editingProduct.set(p);
    this.productForm = {
      name: p.name,
      price: p.price,
      categoryId: p.categoryId,
      imageUrl: p.imageUrl || this.getFallbackDishImage(p),
      isActive: p.isActive !== false
    };
    this.showProductModal.set(true);
  }

  closeProductModal(): void {
    this.showProductModal.set(false);
    this.editingProduct.set(null);
  }

  saveProduct(): void {
    if (!this.productForm.name.trim()) {
      this.api.showToast('Please enter a dish name', 'error');
      return;
    }
    if (this.productForm.price <= 0) {
      this.api.showToast('Price must be greater than 0', 'error');
      return;
    }

    this.isSaving.set(true);
    const edit = this.editingProduct();

    if (edit) {
      const req: UpdateProductRequest = {
        name: this.productForm.name.trim(),
        price: this.productForm.price,
        categoryId: Number(this.productForm.categoryId),
        imageUrl: this.productForm.imageUrl?.trim() || null,
        isActive: this.productForm.isActive
      };
      this.api.updateProduct(edit.id, req).subscribe({
        next: () => {
          this.isSaving.set(false);
          this.closeProductModal();
        },
        error: err => {
          this.isSaving.set(false);
          this.api.showToast(err.error?.message || 'Failed to update dish', 'error');
        }
      });
    } else {
      const req: CreateProductRequest = {
        name: this.productForm.name.trim(),
        price: this.productForm.price,
        categoryId: Number(this.productForm.categoryId),
        imageUrl: this.productForm.imageUrl?.trim() || null
      };
      this.api.createProduct(req).subscribe({
        next: () => {
          this.isSaving.set(false);
          this.closeProductModal();
        },
        error: err => {
          this.isSaving.set(false);
          this.api.showToast(err.error?.message || 'Failed to create dish', 'error');
        }
      });
    }
  }

  // --- Category Modal Handlers ---
  openAddCategoryModal(): void {
    this.editingCategory.set(null);
    this.categoryForm = {
      name: '',
      sortOrder: this.api.categories().length + 1
    };
    this.showCategoryModal.set(true);
  }

  openEditCategoryModal(c: CategoryDto): void {
    this.editingCategory.set(c);
    this.categoryForm = {
      name: c.name,
      sortOrder: c.sortOrder
    };
    this.showCategoryModal.set(true);
  }

  closeCategoryModal(): void {
    this.showCategoryModal.set(false);
    this.editingCategory.set(null);
  }

  saveCategory(): void {
    if (!this.categoryForm.name.trim()) {
      this.api.showToast('Please enter a category name', 'error');
      return;
    }

    this.isSaving.set(true);
    const edit = this.editingCategory();

    if (edit) {
      const req: UpdateCategoryRequest = {
        name: this.categoryForm.name.trim(),
        sortOrder: Number(this.categoryForm.sortOrder)
      };
      this.api.updateCategory(edit.id, req).subscribe({
        next: () => {
          this.isSaving.set(false);
          this.closeCategoryModal();
        },
        error: err => {
          this.isSaving.set(false);
          this.api.showToast(err.error?.message || 'Failed to update category', 'error');
        }
      });
    } else {
      const req: CreateCategoryRequest = {
        name: this.categoryForm.name.trim(),
        sortOrder: Number(this.categoryForm.sortOrder)
      };
      this.api.createCategory(req).subscribe({
        next: () => {
          this.isSaving.set(false);
          this.closeCategoryModal();
        },
        error: err => {
          this.isSaving.set(false);
          this.api.showToast(err.error?.message || 'Failed to create category', 'error');
        }
      });
    }
  }

  deleteCategory(c: CategoryDto): void {
    if (c.productCount && c.productCount > 0) {
      this.api.showToast(`Cannot delete '${c.name}' because it contains ${c.productCount} dishes.`, 'error');
      return;
    }
    if (confirm(`Are you sure you want to delete category '${c.name}'?`)) {
      this.api.deleteCategory(c.id).subscribe();
    }
  }
}
