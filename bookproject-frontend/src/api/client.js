import axios from 'axios'
import { useAuthStore } from '@/stores/auth'

const apiClient = axios.create({
  // Reads VITE_API_URL from a .env file if present; otherwise falls back to
  // the local backend so nothing needs to change for local development.
  baseURL: import.meta.env.VITE_API_URL || 'http://localhost:5229',
  headers: { 'Content-Type': 'application/json' }
})

apiClient.interceptors.request.use(config => {
  const token = localStorage.getItem('token')
  if (token) config.headers.Authorization = `Bearer ${token}`
  return config
})

apiClient.interceptors.response.use(
  res => res,
  err => {
    if (err.response?.status === 401) {
      localStorage.removeItem('token')
      window.location.href = '/login'
    }
    return Promise.reject(err)
  }
)

export default apiClient
