(() => {
 'use strict';
 document.querySelectorAll('[data-student-picker]').forEach(root => {
  const results=root.querySelector('[data-student-results]'),all=root.querySelector('[data-select-all]'),values=root.querySelector('[data-selected-values]');
  const count=root.querySelector('[data-selected-count]'),feedback=root.querySelector('[data-selection-feedback]');
  const form=root.closest('form'),course=form.matches('[data-course-preparation]');
  const scope=course?form.querySelector('[name="ScopeId"]'):null;
  const initial=JSON.parse(root.querySelector('[data-initial-selection]').value)||{};
  const chosen=new Set(initial.StudentIds||[]),excluded=new Set(initial.ExcludedIds||[]);all.checked=!!initial.AllMatching;
  let total=Number(results.querySelector('[data-total]').dataset.total),pending=null,loading=false;
  const filters=()=>[...root.querySelectorAll('[data-student-filter]')];
  function update(){
   const selected=all.checked?total-excluded.size:chosen.size;
   count.textContent=`Đã chọn ${selected} sinh viên`;
   root.querySelector('[data-matching-count]').textContent=String(total);
   values.replaceChildren();
   (all.checked?excluded:chosen).forEach(id=>{const input=document.createElement('input');input.type='hidden';input.name=all.checked?'Selection.ExcludedIds':'Selection.StudentIds';input.value=String(id);values.append(input);});
   const boxes=[...results.querySelectorAll('[data-student-id]')];boxes.forEach(box=>box.checked=all.checked?!excluded.has(Number(box.dataset.studentId)):chosen.has(Number(box.dataset.studentId)));
   const page=results.querySelector('[data-select-page]');if(page){page.checked=boxes.length>0&&boxes.every(b=>b.checked);page.indeterminate=boxes.some(b=>b.checked)&&!page.checked;}
  }
  function clear(){chosen.clear();excluded.clear();all.checked=false;update();}
  function select(box,checked){const id=Number(box.dataset.studentId);if(all.checked){if(checked)excluded.delete(id);else excluded.add(id);}else{if(checked)chosen.add(id);else chosen.delete(id);}}
  async function load(page,reset){
   pending?.abort();pending=new AbortController();const signal=pending.signal;
   if(course&&(!scope.value||scope.value==='0')){invalidateFilter();feedback.textContent='Chọn học phần, đợt và phạm vi chương trình trước khi chọn sinh viên.';return;}
   loading=true;all.disabled=true;root.setAttribute('aria-busy','true');feedback.textContent='Đang tải danh sách sinh viên…';
   const url=new URL(root.dataset.endpoint,location.origin);filters().forEach(f=>{if(f.value)url.searchParams.set(f.name,f.value);});url.searchParams.set('page',String(page));
   if(course){['Module','RoundId','ScopeId'].forEach(name=>url.searchParams.set(name,form.querySelector(`[name="${name}"]`).value));}
   try{
    const response=await fetch(url,{signal,headers:{'X-Requested-With':'XMLHttpRequest'},credentials:'same-origin'});
    if(!response.ok)throw new Error('Không tải được danh sách. Kiểm tra bộ lọc hoặc đăng nhập lại.');
    const html=await response.text();if(signal.aborted)return;
    const parsed=new DOMParser().parseFromString(html,'text/html'),candidate=parsed.querySelector('.sp-candidates');
    if(!candidate)throw new Error('Phiên đăng nhập đã thay đổi. Hãy tải lại trang.');
    results.replaceChildren(document.importNode(candidate,true));total=Number(candidate.dataset.total);all.disabled=false;
    if(reset)clear();else update();feedback.textContent=reset?'Đã áp dụng bộ lọc. Lựa chọn trước được xóa; hãy chọn danh sách mới.':'';
   }catch(e){if(e.name!=='AbortError')feedback.textContent=e.message;}
   finally{if(!signal.aborted){loading=false;root.removeAttribute('aria-busy');}}
  }
  all.addEventListener('change',()=>{chosen.clear();excluded.clear();update();});
  root.querySelector('[data-clear-selection]').addEventListener('click',clear);
  root.querySelector('[data-filter-students]').addEventListener('click',()=>load(1,true));
  root.querySelector('[data-clear-filter]').addEventListener('click',()=>{filters().forEach(f=>f.value='');load(1,true);});
  function invalidateFilter(){pending?.abort();loading=false;root.removeAttribute('aria-busy');clear();feedback.textContent='Bộ lọc đã thay đổi. Nhấn Lọc sinh viên trước khi chọn lại.';results.querySelectorAll('input,button').forEach(e=>e.disabled=true);all.disabled=true;}
  filters().forEach(f=>f.addEventListener(f.tagName==='INPUT'?'input':'change',invalidateFilter));
  if(course){
   scope.addEventListener('change',()=>{invalidateFilter();load(1,true);});
   form.querySelector('[name="RoundId"]').addEventListener('change',invalidateFilter);
   if(!scope.value||scope.value==='0'){invalidateFilter();feedback.textContent='Chọn học phần, đợt và phạm vi chương trình trước khi chọn sinh viên.';}
  }
  results.addEventListener('change',event=>{const target=event.target;if(target.matches('[data-student-id]'))select(target,target.checked);if(target.matches('[data-select-page]'))results.querySelectorAll('[data-student-id]').forEach(b=>select(b,target.checked));update();});
  results.addEventListener('click',event=>{const button=event.target.closest('[data-student-page]');if(button){event.preventDefault();load(Number(button.dataset.studentPage),false);}});
  root.closest('form').addEventListener('submit',event=>{if(root.closest('fieldset')?.disabled)return;if(loading||all.disabled){event.preventDefault();feedback.textContent='Cần tải xong danh sách theo bộ lọc trước khi xem trước.';return;}if((all.checked?total-excluded.size:chosen.size)<1){event.preventDefault();feedback.textContent='Chọn ít nhất một sinh viên trước khi xem trước.';}});
  update();
 });
})();
