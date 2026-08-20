import client from './client'

export const booksApi = {
  // indexes: null serializes array params as repeated keys (genreIds=1&genreIds=5)
  // so they bind to List<int> on the backend.
  getAll: (params) => client.get('/book', { params, paramsSerializer: { indexes: null } }),
  getById: (id) => client.get(`/book/${id}`),
  create: (data) => client.post('/book/manual', data),
  update: (id, data) => client.put(`/book/${id}`, data),
  delete: (id) => client.delete(`/book/${id}`),
}
