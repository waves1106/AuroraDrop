// SPDX-License-Identifier: GPL-2.0-only
#include <stdint.h>
#include <stddef.h>
#include <stdio.h>
#include <assert.h>
#include <errno.h>
#include "radiotap_iter.h"
typedef struct ieee80211_radiotap_header Header;
_Static_assert(sizeof(Header)==8 && offsetof(Header,it_present)==4, "wire ABI");
_Static_assert(_Alignof(Header)==1, "wire packing");
int main(void) {
    for(int shift=0;shift<4;shift++) {
        _Alignas(8) uint8_t bytes[32]={0};
        uint8_t *p=bytes+shift;
        Header *h=(Header*)p;
        struct ieee80211_radiotap_iterator it;
        p[2]=9; p[4]=2; p[8]=42;
        assert(!ieee80211_radiotap_iterator_init(&it,h,9,NULL));
        assert(!ieee80211_radiotap_iterator_next(&it) && *it.this_arg==42);
        p[4]=0; p[7]=128; p[2]=12; p[8]=0;
        assert(!ieee80211_radiotap_iterator_init(&it,h,12,NULL));
        assert(ieee80211_radiotap_iterator_next(&it)==-ENOENT);
        p[11]=128;
        assert(ieee80211_radiotap_iterator_init(&it,h,12,NULL)==-EINVAL);
        p[2]=7;
        assert(ieee80211_radiotap_iterator_init(&it,h,12,NULL)==-EINVAL);
        p[2]=12;
        assert(ieee80211_radiotap_iterator_init(&it,h,11,NULL)==-EINVAL);
    }
    printf("PASS offsets=0..3 cases=20 header=%zu present=%zu iterator=%zu\n",sizeof(Header),offsetof(Header,it_present),sizeof(struct ieee80211_radiotap_iterator));
}
