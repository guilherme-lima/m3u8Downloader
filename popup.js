async function loadList() {
  const data = await chrome.storage.local.get(["m3u8List", "lastFileName", "lastSavePath"]);
  const list = data.m3u8List || [];
  const select = document.getElementById("m3u8List");
  select.innerHTML = "";

  if (list.length === 0) {
    const opt = document.createElement("option");
    opt.textContent = "Nenhum arquivo .m3u8 detectado nesta página";
    opt.disabled = true;
    opt.selected = true;
    select.appendChild(opt);
  } else {
    list.forEach(url => {
      const opt = document.createElement("option");
      const fileName = url.split("/").pop() || url;
      opt.value = url;
      opt.textContent = fileName;
      select.appendChild(opt);
    });
  }

  if (data.lastFileName) document.getElementById("fileName").value = data.lastFileName;
  if (data.lastSavePath) document.getElementById("savePath").value = data.lastSavePath;
}

document.getElementById("downloadBtn").addEventListener("click", async () => {
  const url = document.getElementById("m3u8List").value;
  const fileName = document.getElementById("fileName").value.trim();
  const savePath = document.getElementById("savePath").value.trim();
  const btn = document.getElementById("downloadBtn");

  if (!url || !fileName || !savePath) {
    alert("Preencha todos os campos!");
    return;
  }

  btn.disabled = true;
  btn.textContent = "Baixando...";
  btn.style.opacity = "0.6";
  btn.style.cursor = "not-allowed";

  await chrome.storage.local.set({
    lastFileName: fileName,
    lastSavePath: savePath
  });

  try {
    const response = await fetch("http://localhost:51742/api/download", {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ url, fileName, savePath })
    });

    if (response.ok) {
      alert("Download concluído com sucesso!");
    } else {
      alert("Ocorreu um erro ao iniciar o download.");
      console.error(await response.text());
    }
  } catch (err) {
    alert("Erro ao conectar ao servidor. Verifique se ele está em execução na porta 51742.");
    console.error(err);
  } finally {
    btn.disabled = false;
    btn.textContent = "Baixar com FFmpeg";
    btn.style.opacity = "1";
    btn.style.cursor = "pointer";
  }
});

loadList();
