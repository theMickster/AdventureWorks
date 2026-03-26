import { sleep } from 'k6';
import { createHandleSummary, getProfileOptions, loadTestConfig } from '../config.ts';
import { anonymousGet, authenticatedGet } from '../helpers/http.ts';

export const options = getProfileOptions('smoke', {}, { http_req_duration: ['p(95)<300'] });
export const handleSummary = createHandleSummary('smoke-production');

export default function () {
  // [AllowAnonymous] by design (ReadProductCategoriesController) - reference/dropdown data.
  anonymousGet('/api/v1/products/categories');

  if (!loadTestConfig.authToken) {
    console.warn('K6_AUTH_TOKEN/AUTH_TOKEN not provided; Products/ProductModels endpoints require auth, so smoke-production has nothing further to check.');
    sleep(1);
    return;
  }

  authenticatedGet('/api/v1/products');
  authenticatedGet('/api/v1/products/316');
  authenticatedGet('/api/v1/products/782/components');
  authenticatedGet('/api/v1/products/401/where-used');
  authenticatedGet('/api/v1/products/319/vendors');
  authenticatedGet('/api/v1/products/870/transactions');

  const photo = authenticatedGet('/api/v1/products/782/photos/78');
  authenticatedGet('/api/v1/products/782/photos/78', {
    expectedStatus: 304,
    headers: { 'If-None-Match': photo.headers['Etag'] },
  });
  // Photo 1 exists but belongs to other products.
  authenticatedGet('/api/v1/products/782/photos/1', { expectedStatus: 404 });

  authenticatedGet('/api/v1/products/707/eligible-offers?asOf=2013-06-15&quantity=12');
  authenticatedGet('/api/v1/products/707/eligible-offers?quantity=0', { expectedStatus: 400 });

  authenticatedGet('/api/v1/product-models');
  authenticatedGet('/api/v1/product-models/19/descriptions?culture=fr');
  authenticatedGet('/api/v1/product-models/9999999/descriptions', { expectedStatus: 404 });
  authenticatedGet('/api/v1/inventory/transactions');

  // Product's id route parameter is int-typed, so unlike Departments' short id, 999999999 fits
  // cleanly and yields a genuine 404 (no 400-width binding quirk).
  authenticatedGet('/api/v1/products/999999999', { expectedStatus: 404 });

  sleep(1);
}
