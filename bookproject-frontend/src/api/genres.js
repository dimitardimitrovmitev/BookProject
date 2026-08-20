import client from './client'

export const genresApi = {
  getAll: () => client.get('/genre'),
}
