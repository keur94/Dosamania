import { Component, ChangeDetectionStrategy, inject, signal, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { UsersService } from '../../services/users.service';
import { AuthService } from '../../services/auth.service';
import { UserDetail, UserRole, CreateUserRequest, UpdateUserRequest } from '../../models/user.model';

@Component({
  selector: 'app-user-management',
  standalone: true,
  imports: [CommonModule, FormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './user-management.component.html'
})
export class UserManagementComponent implements OnInit {
  private readonly usersService = inject(UsersService);
  readonly auth = inject(AuthService);

  readonly users = signal<UserDetail[]>([]);
  readonly isLoading = signal(false);
  readonly errorMessage = signal<string | null>(null);
  readonly successMessage = signal<string | null>(null);

  // Add User Modal State
  readonly isAddModalOpen = signal(false);
  readonly newUsername = signal('');
  readonly newPassword = signal('');
  readonly newRole = signal<UserRole>('Captain');
  readonly isSubmittingAdd = signal(false);

  // Edit User Modal State
  readonly isEditModalOpen = signal(false);
  readonly editingUser = signal<UserDetail | null>(null);
  readonly editUsername = signal('');
  readonly editPassword = signal('');
  readonly editRole = signal<UserRole>('Captain');
  readonly editIsActive = signal(true);
  readonly isSubmittingEdit = signal(false);

  // Delete Confirmation State
  readonly userToDelete = signal<UserDetail | null>(null);
  readonly isDeleting = signal(false);

  readonly availableRoles: UserRole[] = ['SuperAdmin', 'Admin', 'Cashier', 'Captain'];

  ngOnInit(): void {
    this.loadUsers();
  }

  loadUsers(): void {
    this.isLoading.set(true);
    this.errorMessage.set(null);
    this.usersService.getUsers().subscribe({
      next: (data) => {
        this.users.set(data);
        this.isLoading.set(false);
      },
      error: (err) => {
        this.isLoading.set(false);
        this.errorMessage.set(err?.error?.message || 'Failed to load users.');
      }
    });
  }

  // --- Add User Modal Handlers ---
  openAddModal(): void {
    this.newUsername.set('');
    this.newPassword.set('');
    this.newRole.set('Captain');
    this.errorMessage.set(null);
    this.successMessage.set(null);
    this.isAddModalOpen.set(true);
  }

  closeAddModal(): void {
    this.isAddModalOpen.set(false);
  }

  submitAddUser(): void {
    const username = this.newUsername().trim();
    const password = this.newPassword().trim();
    const role = this.newRole();

    if (!username || !password) {
      this.errorMessage.set('Username and password are required.');
      return;
    }

    this.isSubmittingAdd.set(true);
    this.errorMessage.set(null);

    const req: CreateUserRequest = { username, password, role };
    this.usersService.createUser(req).subscribe({
      next: (created) => {
        this.isSubmittingAdd.set(false);
        this.closeAddModal();
        this.successMessage.set(`User '${created.username}' created successfully.`);
        this.loadUsers();
      },
      error: (err) => {
        this.isSubmittingAdd.set(false);
        this.errorMessage.set(err?.error?.message || 'Failed to create user.');
      }
    });
  }

  // --- Edit User Modal Handlers ---
  openEditModal(user: UserDetail): void {
    this.editingUser.set(user);
    this.editUsername.set(user.username);
    this.editPassword.set(''); // Blank means do not change password
    this.editRole.set(user.role);
    this.editIsActive.set(user.isActive);
    this.errorMessage.set(null);
    this.successMessage.set(null);
    this.isEditModalOpen.set(true);
  }

  closeEditModal(): void {
    this.isEditModalOpen.set(false);
    this.editingUser.set(null);
  }

  submitEditUser(): void {
    const user = this.editingUser();
    if (!user) return;

    const username = this.editUsername().trim();
    const password = this.editPassword().trim();
    const role = this.editRole();
    const isActive = this.editIsActive();

    if (!username) {
      this.errorMessage.set('Username cannot be empty.');
      return;
    }

    this.isSubmittingEdit.set(true);
    this.errorMessage.set(null);

    const req: UpdateUserRequest = {
      username,
      role,
      isActive
    };
    if (password) {
      req.password = password;
    }

    this.usersService.updateUser(user.id, req).subscribe({
      next: (updated) => {
        this.isSubmittingEdit.set(false);
        this.closeEditModal();
        if (this.auth.currentUser()?.id === updated.id) {
          this.auth.updateCurrentUser({ username: updated.username, role: updated.role });
        }
        this.successMessage.set(`User '${updated.username}' updated successfully.`);
        this.loadUsers();
      },
      error: (err) => {
        this.isSubmittingEdit.set(false);
        this.errorMessage.set(err?.error?.message || 'Failed to update user.');
      }
    });
  }

  // --- Delete Handlers ---
  confirmDelete(user: UserDetail): void {
    this.userToDelete.set(user);
  }

  cancelDelete(): void {
    this.userToDelete.set(null);
  }

  submitDelete(): void {
    const user = this.userToDelete();
    if (!user) return;

    this.isDeleting.set(true);
    this.errorMessage.set(null);

    this.usersService.deleteUser(user.id).subscribe({
      next: () => {
        this.isDeleting.set(false);
        this.userToDelete.set(null);
        this.successMessage.set(`User '${user.username}' deleted successfully.`);
        this.loadUsers();
      },
      error: (err) => {
        this.isDeleting.set(false);
        this.userToDelete.set(null);
        this.errorMessage.set(err?.error?.message || 'Failed to delete user.');
      }
    });
  }

  getRoleBadgeClass(role: string): string {
    switch (role) {
      case 'SuperAdmin':
        return 'bg-purple-500/10 text-purple-600 dark:text-purple-400 border-purple-500/30';
      case 'Admin':
        return 'bg-blue-500/10 text-blue-600 dark:text-blue-400 border-blue-500/30';
      case 'Cashier':
        return 'bg-amber-500/10 text-amber-600 dark:text-amber-400 border-amber-500/30';
      case 'Captain':
        return 'bg-emerald-500/10 text-emerald-600 dark:text-emerald-400 border-emerald-500/30';
      default:
        return 'bg-slate-500/10 text-slate-600 border-slate-500/30';
    }
  }
}
