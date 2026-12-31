const pets = {
  cat:"Mèo", dog:"Cún", bunny:"Thỏ", fox:"Cáo", panda:"Gấu trúc", redpanda:"Gấu trúc đỏ",
  capybara:"Capybara", frog:"Ếch lá", otter:"Rái cá", axolotl:"Kỳ giông", bird:"Chim", owl:"Cú mèo",
  penguin:"Chim cánh cụt", dragon:"Rồng", slime:"Slime", pepe:"Ếch Suy (Pepe)", hazen:"Trứng Bắc Thảo (Hazen)"
};
const list = document.querySelector("#list");
for (const [id,name] of Object.entries(pets)) {
  const button = document.createElement("button");
  button.title = name;
  button.setAttribute("aria-pressed", id === "cat");
  const img = new Image();
  img.src = "pets/" + id + ".png";
  img.alt = name;
  button.append(img);
  button.onclick = () => {
    list.querySelector('[aria-pressed="true"]').setAttribute("aria-pressed",false);
    button.setAttribute("aria-pressed",true);
    document.querySelector("#selected").textContent = name;
    const star = document.querySelector("#star");
    const other = Array.from(document.querySelectorAll(".pets img")).find(el => el.src === img.src);
    if (other) { other.src = star.src; other.alt = star.alt; }
    star.src = img.src;
    star.alt = name;
    if (!matchMedia("(prefers-reduced-motion: reduce)").matches)
      star.animate([{translate:"0 0"},{translate:"0 -16px"},{translate:"0 0"}],350);
  };
  list.append(button);
}
fetch("info.json",{cache:"no-store"}).then(r => r.json()).then(data => {
  document.querySelector("#meta").textContent = "v" + data.history[0].version + "  ·  Windows x64  ·  " + data.size + " MB";
  document.querySelector("#hash").textContent = data.sha256;
}).catch(() => {
  document.querySelector("#hash").textContent = "Chưa tải được mã SHA-256. Hãy thử tải lại trang.";
});
