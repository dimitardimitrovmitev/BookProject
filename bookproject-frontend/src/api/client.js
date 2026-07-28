import axios from 'axios'
import { useAuthStore } from '@/stores/auth'

// Backend origin — used both for API calls and to resolve generated image URLs.
export const API_BASE = import.meta.env.VITE_API_URL || 'http://localhost:5229'

// Generated images come back as relative paths like "/generated/xyz.png".
// Resolve them against the backend origin; pass through absolute URLs unchanged.
export function resolveMediaUrl(path) {
  if (!path) return ''
  if (/^https?:\/\//i.test(path)) return path
  return `${API_BASE}${path.startsWith('/') ? '' : '/'}${path}`
}

const apiClient = axios.create({
  baseURL: API_BASE,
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
