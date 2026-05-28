// https://vite.dev/config/
export default {
    server: {
        host: true,
        watch: {
            ignored: ['!**/dist/'],
            usePolling: true
        }
    },
    preview: {
        host: true
    }
 }
