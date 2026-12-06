// @ts-check
const eslint = require('@eslint/js');
const { defineConfig } = require('eslint/config');
const tseslint = require('typescript-eslint');
const angular = require('angular-eslint');
const prettier = require('eslint-config-prettier/flat');

module.exports = defineConfig([
    {
        files: ['**/*.ts'],
        extends: [
            eslint.configs.recommended,
            tseslint.configs.recommended,
            tseslint.configs.stylistic,
            angular.configs.tsRecommended,
        ],
        processor: angular.processInlineTemplates,
        rules: {
            '@angular-eslint/directive-selector': [
                'error',
                { type: 'attribute', prefix: 'app', style: 'camelCase' },
            ],
            '@angular-eslint/component-selector': [
                'error',
                { type: 'element', prefix: 'app', style: 'kebab-case' },
            ],
            '@typescript-eslint/no-explicit-any': 'error',
            // Logging goes through the Logger service so it can be redirected to monitoring in one place.
            'no-console': 'error',
        },
    },
    {
        // main.ts reports bootstrap failures before dependency injection (and so the Logger) exists.
        files: ['src/app/core/logging/logger.service.ts', 'src/main.ts'],
        rules: { 'no-console': 'off' },
    },
    {
        files: ['**/*.html'],
        extends: [angular.configs.templateRecommended, angular.configs.templateAccessibility],
        rules: {},
    },
    // Last, so Prettier alone owns formatting and the two tools never disagree.
    prettier,
]);
