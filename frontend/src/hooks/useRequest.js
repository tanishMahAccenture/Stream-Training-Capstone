import { useEffect, useState } from 'react'
import { getRequest } from '../api/serviceDeskApi'
import { getErrorMessage } from '../api/client'

export default function useRequest(requestId) {
  const [request, setRequest] = useState(null)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')
  const [version, setVersion] = useState(0)

  useEffect(() => {
    const controller = new AbortController()
    async function load() {
      setLoading(true)
      setError('')
      setRequest(null)
      if (!/^\d+$/.test(requestId) || Number(requestId) < 1 || Number(requestId) > 2147483647) {
        setError('This request could not be found.')
        setLoading(false)
        return
      }
      try {
        const result = await getRequest(Number(requestId), controller.signal)
        if (!controller.signal.aborted) setRequest(result)
      } catch (error) {
        if (!controller.signal.aborted) setError(getErrorMessage(error))
      } finally {
        if (!controller.signal.aborted) setLoading(false)
      }
    }
    load()
    return () => controller.abort()
  }, [requestId, version])

  return { request, setRequest, loading, error, reload: () => setVersion((value) => value + 1) }
}
