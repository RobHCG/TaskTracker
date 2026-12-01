import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

// https://vite.dev/config/
export default defineConfig({
  plugins: [react()],
  server: {
    proxy: {
      '/api/tasks': 'http://localhost:5080',
      '/api/notifications': 'http://localhost:5090',
      '/api/assistant': 'http://localhost:5110',
    },
  },
})
