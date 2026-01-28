import { test, expect, request } from '@playwright/test';
import fs from 'fs';
import path from 'path';

const collectionPath = path.join(
  __dirname,
  '../../Find That Book API.postman_collection.json'
);

const collection = JSON.parse(fs.readFileSync(collectionPath, 'utf-8'));

function flattenItems(items: any[], parentName = ''): any[] {
  return items.flatMap(item => {
    const name = parentName ? `${parentName} › ${item.name}` : item.name;

    if (item.item) {
      return flattenItems(item.item, name);
    }

    return [{ ...item, fullName: name }];
  });
}

const requests = flattenItems(collection.item);

test.describe('Postman API Collection', () => {
  for (const item of requests) {
    test(item.fullName, async ({ request }) => {
      const method = item.request.method;
      const url = item.request.url.replace('{{BaseURL}}', '');

      const headers =
        item.request.header?.reduce((acc: any, h: any) => {
          acc[h.key] = h.value;
          return acc;
        }, {}) || {};

      const body =
        item.request.body?.mode === 'raw'
          ? JSON.parse(item.request.body.raw)
          : undefined;

      const response = await request.fetch(url, {
        method,
        headers,
        data: body,
      });

      // ✅ Basic assertions (customize as needed)
      expect(response.ok()).toBeTruthy();

      const json = await response.json().catch(() => null);
      expect(json).not.toBeNull();
    });
  }
});