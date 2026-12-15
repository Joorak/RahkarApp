# Rahkar API Reference

Base URL (dev): `http://localhost:5080`

OpenAPI / Scalar: `/scalar/v1`

---

## Auth
| Method | Path | Body | Description |
|--------|------|------|-------------|
| POST | `/api/auth/otp/send` | `{ mobile }` | ارسال کد OTP |
| POST | `/api/auth/otp/verify` | `{ mobile, code, rememberMe? }` | تأیید و JWT |

## Catalog (مشتری)
| Method | Path | Description |
|--------|------|-------------|
| GET | `/api/categories` | گروه‌های کالا |
| GET | `/api/plans?categoryId=` | طرح‌های فعال (+ تضامین و مدارک) |
| GET | `/api/plans/{id}` | جزئیات طرح |
| GET | `/api/products` | جستجوی کالا |
| GET | `/api/products/{id}` | جزئیات کالا |
| GET | `/api/product-attributes` | خصوصیات فیلترپذیر |

## Requests / Wizard
| Method | Path | Description |
|--------|------|-------------|
| POST | `/api/requests` | ایجاد درخواست |
| GET | `/api/requests/{id}` | جزئیات درخواست |
| GET | `/api/requests/customer/{customerId}` | درخواست‌های مشتری |
| PUT | `/api/requests/{id}/wizard-step` | ذخیره مرحله ویزارد |
| PUT | `/api/requests/{id}/vehicle-goods` | ثبت مشخصات خودرو |
| GET | `/api/requests/{id}/collaterals` | تضامین درخواست |
| POST | `/api/requests/{id}/collaterals` | ثبت/ویرایش تضامین (+صیاد) |
| GET | `/api/requests/{id}/installments` | جدول اقساط |
| GET | `/api/requests/{id}/payments` | پرداخت‌های درخواست |
| GET | `/api/requests/{id}/contract-print` | چاپ قرارداد با جایگزینی پارامترها |
| GET | `/api/requests/{id}/contracts` | قراردادهای وابسته |

### پارامترهای قالب قرارداد
`{{CustomerName}}` `{{NationalId}}` `{{Mobile}}` `{{RequestNumber}}`  
`{{FacilityAmount}}` `{{InstallmentCount}}` `{{InterestRate}}` `{{PlanTitle}}`  
`{{ContractDate}}` `{{FirstDueDate}}` `{{InstallmentAmount}}`

## Installments / Payments
| Method | Path | Description |
|--------|------|-------------|
| POST | `/api/installments/calculate` | محاسبه PMT |
| GET | `/api/installments/{requestId}` | اقساط |
| POST | `/api/installments/{requestId}/generate` | تولید اقساط |
| GET | `/api/installments/{id}/pay-preview` | پیش‌نمایش پرداخت قسط |
| POST | `/api/installments/{id}/pay` | ثبت پرداخت قسط |
| GET | `/api/persons/{personId}/payments` | همه پرداخت‌های شخص |

## Profile / Messages
| Method | Path | Description |
|--------|------|-------------|
| GET | `/api/persons/{id}/profile` | پروفایل |
| PUT | `/api/persons/{id}/profile` | ویرایش پروفایل |
| GET | `/api/persons/{id}/contracts` | قراردادهای شخص |
| GET | `/api/persons/{personId}/messages` | پیام‌ها |
| POST | `/api/messages/{id}/read` | خوانده‌شدن پیام |

## Inquiries / Sayyad
| Method | Path | Description |
|--------|------|-------------|
| POST | `/api/sayyad/inquire` | استعلام صیاد |
| POST | `/api/sayyad/register-receipt` | ثبت وصول |
| POST | `/api/sayyad/transfer` | انتقال |

## Admin — Plans
| Method | Path | Description |
|--------|------|-------------|
| GET | `/api/admin/plans` | همه طرح‌ها (با تعداد/لیست تضامین و مدارک) |
| GET | `/api/admin/plans/{id}` | جزئیات طرح |
| POST | `/api/admin/plans` | ایجاد طرح |
| PUT | `/api/admin/plans/{id}` | ویرایش طرح |
| POST | `/api/admin/plans/{id}/toggle` | فعال/غیرفعال |
| POST | `/api/admin/plans/{id}/collaterals` | افزودن تضامین الزامی |
| DELETE | `/api/admin/plans/{planId}/collaterals/{itemId}` | حذف تضامین |
| POST | `/api/admin/plans/{id}/documents` | افزودن مدرک الزامی |
| DELETE | `/api/admin/plans/{planId}/documents/{itemId}` | حذف مدرک |
| PUT | `/api/admin/plans/{id}/contract-template` | ذخیره قالب قرارداد `{ body }` |

## Admin — Packages / Inquiries
| Method | Path | Description |
|--------|------|-------------|
| GET | `/api/admin/packages` | لیست پکیج‌ها |
| GET | `/api/admin/packages/{id}` | جزئیات + آیتم‌های استعلام |
| POST | `/api/admin/packages` | ایجاد پکیج |
| POST | `/api/admin/packages/{id}/items` | افزودن استعلام به پکیج `{ inquiryDefinitionId, isRequired? }` |
| DELETE | `/api/admin/packages/{pkgId}/items/{itemId}` | حذف استعلام از پکیج |
| GET | `/api/admin/inquiries` | تعریف استعلام‌ها |

## Admin — Requests / Contracts
| Method | Path | Description |
|--------|------|-------------|
| GET | `/api/admin/requests` | درخواست‌ها (بدون جاری/تسویه مگر `contracted=true`) |
| POST | `/api/admin/requests/{id}/review` | تأیید/رد کارشناس |
| GET | `/api/admin/contracts` | قراردادها |
| GET | `/api/admin/finance/summary` | خلاصه مالی |
| GET | `/api/admin/sms-templates` | الگوهای پیامک |
| POST | `/api/admin/sms-templates` | ایجاد الگو |
| POST | `/api/admin/sms/send` | ارسال پیامک |
| GET | `/api/admin/cheques` | چک‌ها |
| POST | `/api/admin/cheques/change-status` | تغییر وضعیت چک |
| POST | `/api/admin/cheques/bank-dispatch` | ارسال به بانک |
| POST | `/api/admin/cheques/import-status` | ورود اکسل وضعیت |

## Admin — Products / Categories
| Method | Path | Description |
|--------|------|-------------|
| GET | `/api/admin/products` | لیست کالا |
| POST | `/api/admin/products` | ثبت کالا |
| POST | `/api/admin/categories` | ثبت گروه کالا |

---

پاسخ طرح (`MapPlan`) شامل فیلدهای زیر است:

```json
{
  "id": "...",
  "code": "...",
  "title": "...",
  "isActive": true,
  "interestRate": 23,
  "inquiryPackageId": "...",
  "collateralCount": 2,
  "documentCount": 1,
  "collaterals": [{ "id": "...", "collateralType": "ضامن", "title": "...", "minCount": 1 }],
  "documents": [{ "id": "...", "documentType": "کارت ملی", "title": "...", "isMandatory": true }],
  "contractTemplateBody": "..."
}
```
