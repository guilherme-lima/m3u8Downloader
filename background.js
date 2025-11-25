let lastUrls = {}; 
chrome.webRequest.onCompleted.addListener(
  (details) => {
    if (details.url.includes(".m3u8")) {
      chrome.storage.local.get(["m3u8List"], (result) => {
        const list = result.m3u8List || [];
        if (!list.includes(details.url)) {
          list.push(details.url);
          chrome.storage.local.set({ m3u8List: list });
          console.log("🎬 Novo .m3u8 detectado:", details.url);
        }
      });
    }
  },
  { urls: ["<all_urls>"] }
);

chrome.tabs.onUpdated.addListener((tabId, changeInfo, tab) => {
  if (changeInfo.url) {
    const lastUrl = lastUrls[tabId];
    if (lastUrl !== changeInfo.url) {
      lastUrls[tabId] = changeInfo.url
      chrome.storage.local.set({ m3u8List: [] }, () => {
        console.log("🧹 URL mudou → limpando lista de m3u8");
      });
    }
  }
});

chrome.tabs.onRemoved.addListener((tabId) => {
  delete lastUrls[tabId];
});
