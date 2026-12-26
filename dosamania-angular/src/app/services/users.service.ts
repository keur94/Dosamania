import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { CreateUserRequest, UpdateUserRequest, UserDetail } from '../models/user.model';
import { getApiBaseUrl } from '../utils/api-url.util';

@Injectable({ providedIn: 'root' })
export class UsersService {
  private readonly http = inject(HttpClient);

  getUsers(): Observable<UserDetail[]> {
    return this.http.get<UserDetail[]>(`${getApiBaseUrl()}/users`);
  }

  getUser(id: number): Observable<UserDetail> {
    return this.http.get<UserDetail>(`${getApiBaseUrl()}/users/${id}`);
  }

  createUser(request: CreateUserRequest): Observable<UserDetail> {
    return this.http.post<UserDetail>(`${getApiBaseUrl()}/users`, request);
  }

  updateUser(id: number, request: UpdateUserRequest): Observable<UserDetail> {
    return this.http.put<UserDetail>(`${getApiBaseUrl()}/users/${id}`, request);
  }

  deleteUser(id: number): Observable<{ message: string }> {
    return this.http.delete<{ message: string }>(`${getApiBaseUrl()}/users/${id}`);
  }
}
