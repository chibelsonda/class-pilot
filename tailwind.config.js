/** @type {import('tailwindcss').Config} */
export default {
  darkMode: 'class',
  content: ['./ui/index.html', './ui/src/**/*.{vue,ts,tsx}'],
  theme: {
    extend: {
      colors: {
        ink: '#0b0f0e',
        canvas: '#f4f7f5',
        slate: {
          50: '#fafafa',
          100: '#f5f5f5',
          200: '#e5e5e5',
          300: '#d4d4d4',
          400: '#b8b8b8',
          500: '#a3a3a3',
          600: '#737373',
          700: '#525252',
          800: '#262626',
          900: '#171717',
          950: '#0a0a0a',
        },
        brand: {
          50: '#eef2ff',
          100: '#e0e7ff',
          200: '#c7d2fe',
          300: '#a5b4fc',
          400: '#818cf8',
          500: '#6366f1',
          600: '#4f46e5',
          700: '#4338ca',
          800: '#3730a3',
          900: '#312e81',
          950: '#1e1b4b',
        },
      },
      fontFamily: {
        sans: [
          '-apple-system',
          'BlinkMacSystemFont',
          'Segoe UI Variable',
          'Segoe UI',
          'Helvetica Neue',
          'Arial',
          'sans-serif',
        ],
      },
      // Keep the existing type sizes while giving system UI fonts enough
      // vertical room to remain readable in dense forms, lists, and tables.
      fontSize: {
        xs: ['0.75rem', { lineHeight: '1.125rem' }],
        sm: ['0.875rem', { lineHeight: '1.375rem' }],
        base: ['1rem', { lineHeight: '1.625rem' }],
      },
      fontWeight: {
        normal: '400',
        medium: '450',
        semibold: '500',
        bold: '600',
        extrabold: '700',
      },
      boxShadow: { panel: '0 1px 2px rgb(16 24 40 / 0.04), 0 12px 32px rgb(16 24 40 / 0.05)' },
    },
  },
  plugins: [],
};
