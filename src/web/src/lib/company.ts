/**
 * Single source of truth for the merchant's legal + contact details.
 * Shown on Contact, Terms, Privacy, the Footer, and the pricing page so the
 * information Flitt requires for go-live stays consistent everywhere.
 *
 * Legal form: individual entrepreneur (ინდ. მეწარმე).
 */
export const COMPANY = {
  /** Registered merchant name (საფირმო სახელწოდება), prefixed with the legal form. */
  legalNameKa: 'ინდ. მეწარმე ნიკა კაკაშვილი',
  legalNameEn: 'Individual Entrepreneur Nika Kakashvili',
  /** საიდენტიფიკაციო კოდი. */
  idCode: '01417060056',
  /** Display form (spaced) and tel: href form (no spaces). */
  phone: '+995 591 70 87 49',
  phoneHref: '+995591708749',
  email: 'craftnowteam@gmail.com',
  /** City only — no street, per the go-live decision. */
  cityKa: 'თბილისი, საქართველო',
  cityEn: 'Tbilisi, Georgia',
} as const;
