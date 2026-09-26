export interface User {
  id: string;
  firstName: string;
  lastName: string;
  email: string;
  address: string;
  city: string;
  /** Formato yyyy-MM-dd */
  birthDate: string;
  phoneNumber: string;
}
