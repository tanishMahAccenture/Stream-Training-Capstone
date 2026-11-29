import { api } from './client'

export async function authenticate(credentials) {
  const response = await api.post('/Authenticate', credentials)
  return response.data
}

export async function getAllRequests(signal) {
  try {
    const response = await api.get('/GetAllRequest', { signal })
    return response.data
  } catch (error) {
    // The assessment API returns 404, rather than [], when the admin list is empty.
    if (error.response?.status === 404 && error.response.data?.detail === 'No service requests found.') return []
    throw error
  }
}

export async function getUserRequests(userName, signal) {
  const response = await api.get('/GetRequestByuserName', { params: { userName }, signal })
  return response.data
}

export async function getRequest(requestId, signal) {
  const response = await api.get('/GetRequestById', { params: { reqId: requestId }, signal })
  return response.data
}

export async function createRequest(input) {
  const response = await api.post('/CreateNewSerRequest', input)
  return response.data
}

export async function reopenRequest(requestId, justification) {
  const response = await api.post('/reopen', { requestId, justification })
  return response.data
}

export async function closeRequest(requestId) {
  const response = await api.post('/CloseRequest', null, { params: { id: requestId } })
  return response.data
}

export async function deleteRequest(requestId) {
  const response = await api.delete('/Delete', { params: { id: requestId } })
  return response.data
}

export async function getSummary(userName, signal) {
  const response = await api.get('/GetSummary', { params: { userName }, timeout: 75000, signal })
  return response.data
}
