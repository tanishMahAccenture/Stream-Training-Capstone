import axios from 'axios'
import { readSession } from './session'

// Change this URL if the API runs at a different address on another machine.
export const apiBaseUrl = 'https://localhost:7224/api/ITSRPAPI'

export const api = axios.create({
  baseURL: apiBaseUrl,
  timeout: 15000,
})

// Add the current token to protected API calls in one place.
api.interceptors.request.use((config) => {
  const session = readSession()
  if (session && config.url !== '/Authenticate') {
    config.headers.Authorization = `Bearer ${session.accessToken}`
  }
  return config
})

export function getErrorMessage(error) {
  const status = error.response?.status
  if (!status) return 'We could not connect. Please try again in a moment.'
  if (status === 401) return 'Invalid username or password.'
  if (status === 403) return 'You do not have permission to access this request.'
  if (status === 404) return error.response.data?.detail || 'The requested record was not found.'
  if (status === 409) return 'This request has changed. Refresh the page and try again.'
  if (status === 503) return 'AI summaries are unavailable. You can continue managing requests.'
  if (status === 504) return 'The summary took too long. Please try again.'
  if (status === 502) return 'We could not generate the summary. Please try again.'

  const errors = error.response?.data?.errors
  if (errors) return Object.values(errors).flat().join(' ')
  return 'Something went wrong. Please try again.'
}
