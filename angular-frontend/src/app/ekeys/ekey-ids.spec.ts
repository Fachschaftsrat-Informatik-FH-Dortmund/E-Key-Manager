import { FormControl } from '@angular/forms';

import { ekeyIds, ekeyIdsGueltig } from './ekey-ids';

describe('ekeyIds', () => {
  it.each([
    ['ABCDEFGH1,ABCDEFGH2', ['ABCDEFGH1', 'ABCDEFGH2']],
    ['12345, 23456 ,ABCDEFGH1', ['12345', '23456', 'ABCDEFGH1']],
    ['12345\n23456\n12345\n', ['12345', '23456']],
  ])('liest %j und lässt die Eingabe zu', (eingabe, ids) => {
    expect(ekeyIds(eingabe)).toEqual(ids);
    expect(ekeyIdsGueltig(new FormControl(eingabe, { nonNullable: true }))).toBeNull();
  });

  it('nennt die ungültigen IDs', () => {
    expect(ekeyIdsGueltig(new FormControl('12345,123,ABCDEFGH1', { nonNullable: true }))).toEqual({ ekeyIds: ['123'] });
    expect(ekeyIdsGueltig(new FormControl(' , ', { nonNullable: true }))).toEqual({ required: true });
  });
});
