# Upstream v2.6.0 → v2.6.6 review ledger

Only dd45e4d has been ported and tested in this candidate. All other rows remain Pending review/selection; metadata retrieval is not a completed source audit. Duplicate 700b6ec is reverted by 4aacba1 upstream; do not port both. New features remain frozen.

| Commit | Subject | Status |
|---|---|---|
| [1342011937f3](https://github.com/zheznanohana/nekodrop/commit/1342011937f3106e81522ecac0519b8fe3d0abe0) | Credits: add @xiaohei2333 (#204) and @GUOLTAI (#244) | Pending |
| [dcde8bcdc953](https://github.com/zheznanohana/nekodrop/commit/dcde8bcdc95359a93b1edffe4a1b00dc6bfd244f) | Manga themes: ink and comic accents | Pending |
| [7d29cb8dc767](https://github.com/zheznanohana/nekodrop/commit/7d29cb8dc767bedc7b9544e1522a5d84de2b72a4) | Client: touch panning and smooth wheel scrolling | Pending |
| [bdffc18dad30](https://github.com/zheznanohana/nekodrop/commit/bdffc18dad30ef8d1533fc93cac72365f6b219aa) | settings: 固定 AirDrop 信道（默认关闭的高级设置） | Pending |
| [773ab302238a](https://github.com/zheznanohana/nekodrop/commit/773ab302238aa7f7a96e9e7c922b806d189ffdf6) | client: 用 Apple ID 登录后也能导入通讯录 | Pending |
| [f46c1e5584fd](https://github.com/zheznanohana/nekodrop/commit/f46c1e5584fd54732b9ad92d0f001225c669b529) | Merge pull request #249 from GGBond-cer/feat/ui-manga-theme | Pending |
| [93f223a2d55c](https://github.com/zheznanohana/nekodrop/commit/93f223a2d55c740f7f294a606439d3a6e4dec941) | Merge branch 'pr251' into review/final | Pending |
| [65cf93e1e0d9](https://github.com/zheznanohana/nekodrop/commit/65cf93e1e0d903e4af60060a6007973b5b00d524) | Pin channel: fix formatting and add the five locale packs (#251) | Pending |
| [9b9e4997eff7](https://github.com/zheznanohana/nekodrop/commit/9b9e4997eff768a6bc64c854dc3d22aa8a1b3b99) | On demand: start the idle clock when the radio is ready (#239) | Pending |
| [fd90f687f12e](https://github.com/zheznanohana/nekodrop/commit/fd90f687f12eb284282bd4bd26dc3e1cbbecaf88) | v2.6.1 (preview) | Pending |
| [d9f9bb68bd88](https://github.com/zheznanohana/nekodrop/commit/d9f9bb68bd8886440af6efa71c73bd834685a900) | Send native web URLs over AirDrop, LocalSend, and Quick Share | Pending |
| [2d72fccf42dc](https://github.com/zheznanohana/nekodrop/commit/2d72fccf42dc3a1610a51b4d179b3151fbe07408) | Merge pull request #253 from sh17632/contacts-import-always | Pending |
| [a5e28e0fc491](https://github.com/zheznanohana/nekodrop/commit/a5e28e0fc4914d324b928356bbeb67a085f0b5f2) | Merge pull request #254 from Benson5650/feat/airdrop-native-url-send | Pending |
| [df77408c89a6](https://github.com/zheznanohana/nekodrop/commit/df77408c89a62fd222b7c0fea0ad99f55f43d571) | v2.6.2 (preview) | Pending |
| [13ec38f3eacb](https://github.com/zheznanohana/nekodrop/commit/13ec38f3eacb67c0390939f81bd6e93a70c3cd7a) | Improve RTL8922AE AirDrop throughput with Block Ack | Pending |
| [f04e6e1fdd4e](https://github.com/zheznanohana/nekodrop/commit/f04e6e1fdd4ed4e6493b08b61b4bfb6d4d0493fe) | Update RTL8922AE support and benchmark documentation | Pending |
| [c3f99e568cf3](https://github.com/zheznanohana/nekodrop/commit/c3f99e568cf3b44e6483484203f181ed43d4360e) | Merge pull request #256 from dddd-zdf/codex/rtl8922ae-throughput | Pending |
| [503e09510e19](https://github.com/zheznanohana/nekodrop/commit/503e09510e19ea4bb3af0586dc0f5c86b35930da) | v2.6.3 (preview) | Pending |
| [0351b0d25bc3](https://github.com/zheznanohana/nekodrop/commit/0351b0d25bc313728b6f3fda9980b6617c1f1a0c) | README: classify Wi-Fi cards into four support tiers | Pending |
| [dde528d234a2](https://github.com/zheznanohana/nekodrop/commit/dde528d234a2e1e61f2574c82a3b9112e3f1418c) | README: drop emoji from Wi-Fi card support tiers | Pending |
| [ac2864d1e444](https://github.com/zheznanohana/nekodrop/commit/ac2864d1e44403c2f7fa79fd94cc331d2f66c8f6) | Client: log AirDrop progress at most every 2 s per transfer | Pending |
| [25547355b17a](https://github.com/zheznanohana/nekodrop/commit/25547355b17a98f07532658fd65701180d534288) | Fewer MT7922 radio resets; keep the panel clear of an auto-hidden taskbar | Pending |
| [9066a36cc21c](https://github.com/zheznanohana/nekodrop/commit/9066a36cc21cd8d5bbdc12958bceb1aebae77243) | v2.6.4 (preview) | Pending |
| [968227879563](https://github.com/zheznanohana/nekodrop/commit/9682278795639d6827692ccb9c28baf563a31885) | Credits & README: add all recent merged PR contributors | Pending |
| [d90ecd7fb720](https://github.com/zheznanohana/nekodrop/commit/d90ecd7fb720c8c1aa96657719ff670558408a9f) | README: add 5-tier metallic rank badges for Wi-Fi cards | Pending |
| [afd121084d2c](https://github.com/zheznanohana/nekodrop/commit/afd121084d2c053430cbde209c520ae46f751107) | feat(send): add default send devices with 12s auto-dispatch | Pending |
| [6cf9ee1c7d7a](https://github.com/zheznanohana/nekodrop/commit/6cf9ee1c7d7a72f861d1da56431fe4115f6ce68e) | feat(ui): add multi-device drag-and-drop floating window | Pending |
| [cb497c7ff25b](https://github.com/zheznanohana/nekodrop/commit/cb497c7ff25b01d8650ad20e58609988eed64488) | assets(manga): replace CatMark with accurate SVG traced from nekodrop.png | Pending |
| [8d0d979ca943](https://github.com/zheznanohana/nekodrop/commit/8d0d979ca9431fb498fa9d12e27b33e1e8c3a6a6) | fix(theme): disable Win11 Mica backdrop in Manga themes and sync live switches | Pending |
| [5dea32f124ef](https://github.com/zheznanohana/nekodrop/commit/5dea32f124ef98f13f81f1bcf3956f153541f7a0) | style(manga): unify ink and comic theme styling across all windows and controls | Pending |
| [6701e77bdd65](https://github.com/zheznanohana/nekodrop/commit/6701e77bdd65dcfb231221741a1dfbd047f88f2d) | fix(installer): use 64-bit sysnative tools and registry Windows Kits lookup | Pending |
| [12d35507cb83](https://github.com/zheznanohana/nekodrop/commit/12d35507cb833afc1ccb9b57e6985ced8ea3e9bb) | fix(shell): deduplicate Explorer context menu via sparse-package-first reconciliation | Pending |
| [60875a087c58](https://github.com/zheznanohana/nekodrop/commit/60875a087c5869423dd4c6cb1acdcb864df43504) | Document self-service Wi-Fi card adaptation | Pending |
| [24d2e5b3d930](https://github.com/zheznanohana/nekodrop/commit/24d2e5b3d930b00df32448bb8fb2ad1f0207659f) | Merge branch 'pr260' into review/next | Pending |
| [415b98de5467](https://github.com/zheznanohana/nekodrop/commit/415b98de5467da8f01841b868be9c14f5b07121c) | Merge branch 'pr262' into review/next | Pending |
| [0988f5aa6e8e](https://github.com/zheznanohana/nekodrop/commit/0988f5aa6e8eeb024062fb3f36a8a478e47794ea) | Merge branch 'pr264' into review/next | Pending |
| [39aded5f778f](https://github.com/zheznanohana/nekodrop/commit/39aded5f778f64cd73bcdafc64fdc0e9985fb003) | Merge branch 'pr261' into review/next | Pending |
| [54c8af388a2f](https://github.com/zheznanohana/nekodrop/commit/54c8af388a2f45122e6d3800b487619dcd671510) | zh-Hant: adopt Apple's Traditional Chinese wording (#259) | Pending |
| [dd45e4dd6e27](https://github.com/zheznanohana/nekodrop/commit/dd45e4dd6e273a0295596baba331f1d3a30572bd) | Engine: reopen the mDNS socket when sends keep failing (#263) | Ported; offline tests passed; hardware Pending |
| [ebe9f1642291](https://github.com/zheznanohana/nekodrop/commit/ebe9f16422915700621b295ec3e5aa0234067884) | Client: keep the panel clear of an expanded tablet taskbar (#255) | Pending |
| [78d8e99a2784](https://github.com/zheznanohana/nekodrop/commit/78d8e99a2784aff57099f200c8a8ca9067463b37) | v2.6.5 (preview) | Pending |
| [55161f4e44e0](https://github.com/zheznanohana/nekodrop/commit/55161f4e44e08307a55641433721484c773459a5) | Credits: @ZyphrZero's drag-to-send, Manga, installer and menu work | Pending |
| [f4bd88f523b1](https://github.com/zheznanohana/nekodrop/commit/f4bd88f523b16cf3abf53e4521f864aed291a36b) | README: mention drag-to-send and default send devices | Pending |
| [f317a3d98247](https://github.com/zheznanohana/nekodrop/commit/f317a3d9824790143c7b4ccc8fd070f1531f674a) | Merge branch 'pr266' into review/next | Pending |
| [2c716c436285](https://github.com/zheznanohana/nekodrop/commit/2c716c4362851d35513d50fed29714451720e0c5) | CHANGELOG: note #266 | Pending |
| [700b6ec5bef2](https://github.com/zheznanohana/nekodrop/commit/700b6ec5bef25b243be93dbb04c27ab7690946c8) | Engine: reopen the mDNS announcer socket when sends keep failing (#263) | Pending |
| [4aacba12769a](https://github.com/zheznanohana/nekodrop/commit/4aacba12769adb16792a3cf530943b3152ffcf70) | Revert duplicate #263 engine fix (700b6ec) | Pending |
| [c496388e008a](https://github.com/zheznanohana/nekodrop/commit/c496388e008a213809272d61b6bd5c61e0f22869) | Merge remote-tracking branch 'origin/main' into review/next | Pending |
| [1910c44b21fb](https://github.com/zheznanohana/nekodrop/commit/1910c44b21fb149219e1178a8e6846d6fe459719) | Notify LocalSend receivers when link uploads are cancelled | Pending |
| [7db4c0396704](https://github.com/zheznanohana/nekodrop/commit/7db4c03967044f97a790eddf7a63c8782813fc15) | Check AirDrop engine regressions on pull requests | Pending |
| [69daa498225e](https://github.com/zheznanohana/nekodrop/commit/69daa498225e520a92003938916a5d064f579903) | Respect fixed AirDrop channels during automatic fallback | Pending |
| [4c652277938e](https://github.com/zheznanohana/nekodrop/commit/4c652277938e2ee96717c2d38436bd11efcf0979) | Learn an automatic AirDrop channel only after radio spawn | Pending |
| [5bb3c8cd58f8](https://github.com/zheznanohana/nekodrop/commit/5bb3c8cd58f8b445d005c55fc1364517953d823e) | Discard automatic channel moves from replaced radios | Pending |
| [33094b559fc8](https://github.com/zheznanohana/nekodrop/commit/33094b559fc80de9b05cbb5a66d540157adb6ae9) | Merge pull request #267 from Futaoj/codex/pr-airdrop-fixed-channel | Pending |
| [22210b82427b](https://github.com/zheznanohana/nekodrop/commit/22210b82427bfa60442ad31c4ef9ab47224f33d4) | Merge pull request #268 from Futaoj/codex/pr-localsend-link-cancel | Pending |
| [55c91193c4e9](https://github.com/zheznanohana/nekodrop/commit/55c91193c4e94549f468f273dd3f9d1d4a4ced79) | Merge pull request #269 from Futaoj/codex/pr-airdrop-engine-ci | Pending |
| [f3188294404b](https://github.com/zheznanohana/nekodrop/commit/f3188294404bc0c67f0d821310673904ce11bfb0) | Show the drop window when the desktop is in front; v2.6.5 stable | Pending |
| [b9e30f019b1f](https://github.com/zheznanohana/nekodrop/commit/b9e30f019b1feb2ea2ae57a61061d6ee9b2a7575) | Changelog: #267, #268 and #269 in v2.6.5 | Pending |
| [a1117aaecace](https://github.com/zheznanohana/nekodrop/commit/a1117aaecacedf4fd8ecd2a674286bdfdf34c75c) | AX201 SoF/HR2: use 20 MHz on channel 149 automatically; v2.6.6 stable | Pending |
